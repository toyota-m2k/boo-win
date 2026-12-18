using BooWin.DI.contract;
using BooWin.model;
using BooWin.model.editor;
using BooWin.view.dialog;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.Windows.Storage.Pickers;
using Reactive.Bindings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;

namespace BooWin.view.viewmodel;

public class EditorWindowViewModel : IItemService {
    #region Dependencies
    private readonly UtLog Logger = new UtLog("EditorWindowViewModel");
    private IDialogService _dialogService;
    private IPageService _pageService;
    private ISettingsService _settingsService;
    private IEditSessionStore _sessionStore;
    private EditSession? _session;

    #endregion

    #region Reactive Properties

    public ReactivePropertySlim<IEditorItem?> TargetItem { get; } = new ReactivePropertySlim<IEditorItem?>();
    public ReadOnlyReactivePropertySlim<string> WindowTitle { get; }

    #endregion

    #region Commands

    public ReactiveCommand ExitEditorCommand { get; } = new();
    public ReactiveCommand HelpCommand { get; } = new ReactiveCommand();
    public EditorKeyCommand KeyCommandManager { get; }

    #endregion

    #region Internal View Models

    public PlayerViewModel PlayerModel { get; private set; }
    public MediaConvertViewModel ConvertModel { get; private set; }

    #endregion

    #region Construction / Termination

    public EditorWindowViewModel(
        IDialogService dialogService,
        IPageService pageService,
        ISettingsService settingsService,
        IEditSessionStore sessionStore
        ) {
        _dialogService = dialogService;
        _pageService = pageService;
        _settingsService = settingsService;
        _sessionStore = sessionStore;
        PlayerModel = new PlayerViewModel(this, dialogService, pageService, settingsService, forEditor: true);
        PlayerModel.AutoPlay.Value = false;
        ConvertModel = new MediaConvertViewModel(settingsService, dialogService, pageService, TargetItem);
        ConvertModel.SaveAsCommand.Subscribe(SaveAsAsync);
        ConvertModel.SetupFFMpegPathCommand.Subscribe(SetupFFMpegPath);
        ConvertModel.AnalyzeCommand.Subscribe(AnalyzeMedia);
        WindowTitle = TargetItem.Select(item => {
            var name = item?.Name;
            return string.IsNullOrEmpty(name) ? "ButlerDeck" : $"ButlerDeck - {name}";
        }).ToReadOnlyReactivePropertySlim<string>();
        HelpCommand.Subscribe(KeyCommandHelp);
        KeyCommandManager = new EditorKeyCommand(this);
    }

    /**
     * 編集ウィンドウを閉じるときの確認（EditorWindow.Closingイベントハンドラから呼ばれる）
     * preferKeepSession が true なら、セッションを残す選択を優先する。
     * @return true を返したら、EditorWindowを閉じる。
     */
    public async Task<bool> ConfirmCloseAsync(bool preferKeepSession) {
        if (_session == null) {
            return true;
        }
        var result = await EditorWindowDispositionDialog.ShowAsync(_dialogService, _sessionStore, _session, preferKeepSession);
        if (!result.HasValue) return false;
        switch (result.Value.result) {
            case EditorWindowDispositionDialog.DialogResult.OpenNext:
                CloseSession(keep: false);
                return !await OpenSession(result.Value.sessions);   // OpenSession が成功したら、EditorWindowを閉じないので false を返す
            case EditorWindowDispositionDialog.DialogResult.Close_EndSession:
                CloseSession(keep: false);
                return true;    // EditorWindowを閉じる
            default:
            case EditorWindowDispositionDialog.DialogResult.Close_KeepSession:
                CloseSession(keep: true);
                return true;    // EditorWindowを閉じる
        }
    }

    #endregion

    #region EditSession

    public void SetTargetItem(IEditorItem item, EditSession session) {
        TargetItem.Value = item;
        _session = session;
        if (session?.Convert != null) {
            ConvertModel.ApplySettings(session.Convert);
        }
        PlayerModel.SetSource(item);
    }

    /**
     * 現在の編集状態をセッションに反映して保存する
     */
    private void SaveSession() {
        if (TargetItem.Value is not IEditorItem item) return;
        lock (this) {
            var session = _session; // ?? EditSession.FromItem(item, _host);
            if (session == null) return;
            if (PlayerModel.ChapterModel.IsDirty) {
                session.Chapters = PlayerModel.ChapterModel.ChapterList.Value.ToList();
            }
            session.Convert = ConvertModel.ToSettings();
            _sessionStore.Save(session);
        }
    }

    /**
     * ウィンドウを閉じるときに呼ぶ。keep=true ならセッションを残し、false ならセッションとキャッシュを破棄する。
     */
    private void CloseSession(bool keep) {
        //_autoSaveSubscription?.Dispose();
        //_autoSaveSubscription = null;
        if (keep) {
            SaveSession();
        }
        lock (this) {
            //_sessionClosed = true;
            if (!keep && TargetItem.Value is IEditorItem item) {
                _sessionStore.DiscardItem(item);
            }
            _session = null;
        }
    }

    /**
     * セッションを開く。成功したら true を返す。
     */
    private async Task<bool> OpenSession(EditSession? session) {
        if (session == null || !session.IsValid) return false;
        IEditorItem? item = session.SourceKind == EditSourceKind.File
            ? await FileMediaItem.FromPath(session.FilePath)
            : CacheMediaItem.Create(session.FilePath, session.Item, session.SourceKind);
        if (item == null) return false;
        SetTargetItem(item, session);
        return true;
    }
    #endregion

    #region IItemService implementation

    /**
     * PlayerViewModel.SourceMediaItem が変更された時にPlayerViewModelからコールバックされる。
     * Chapter情報は、EditSession が保持しているので、それを返す。
     */
    public Task<List<Chapter>> LoadChapterAsync(IMediaItem item) {
        return Task.FromResult(_session?.Chapters ?? new List<Chapter>());
    }

    /**
     * PlayerViewModel から、SetSource() のタイミングで呼ばれるが、
     * Editorの場合は、自力でセッションとして保存するので、ここでは何もしない。
     */
    public Task<bool> SaveChapterAsync(IMediaItem item, List<Chapter> chapters) {
        return Task.FromResult(true);
    }

    /**
     * ItemをMediaPlayerで再生するためのURLを返す。
     */
    public Uri? GetItemUrl(IMediaItem item, string cmdName = "item") {
        if (item is IEditorItem editorItem) {
            return new Uri(Path.GetFullPath(editorItem.FilePath));
        }
        else {
            return null;
        }
    }

    #endregion

    #region Save / Conversion

    /**
     * 動画を変換してファイルに保存する。
     */
    public async void SaveAsAsync() {
        if (TargetItem.Value is IEditorItem item) {
            var win = _pageService.Window;
            if (win == null) return;
            var chapters = PlayerModel.ChapterModel.ChapterList.Value;
            var ranges = chapters.Any() ? StripScrubRanges(PlayerModel.ChapterModel.EnabledRanges, PlayerModel.NaturalDuration.Value) : null;
            if (ranges != null && ranges.IsEmpty()) {
                await _dialogService.ShowMessage("Error", "No effective ranges.");
                return;
            }

            var outputFilePath = await FileSavePickerBuilder.Create(win)
                .SetTitle("Save Video As")
                .SetIdentifier("SaveVideoAs")
                .AddFileType("Video", ".mp4")
                .SetDefaultFileExtension(".mp4")
                .SetSuggestedFileName(item.Name)
                .SetSuggestedStartLocation(PickerLocationId.VideosLibrary)
                .ShowOverwritePrompt(true)
                .PickAsync();
            if (outputFilePath == null) return;

            WorkFile? workFile = null;
            if (FileUtil.IsSameFile(outputFilePath, item.FilePath)) {
                workFile = WorkFile.CreateTempFile(inSameDir: false, outputFilePath);
                outputFilePath = workFile.Path;
            }

            var processor = new MediaProcessor(ConvertModel.UseFFMpeg.Value) {
                MaxFrameRate = ConvertModel.MaxFrameRate.Value,
                MaxLengthInPixel = ConvertModel.MaxLengthInPixel,
                MaxBitRate = ConvertModel.MaxBitRateDirective,
                CRF = ConvertModel.CRF.Value,
                PreferCodec = ConvertModel.CodecOption.Value,
                Rotation = Rotation.Of(PlayerModel.PlayerAngle.Value)
            };

            var r = await ConvertProgressDialog.ShowAsync(_dialogService, "Saving Video", async (ct, progress) => {
                if (ranges != null) {
                    return await processor.TrimmingAsync(item.FilePath, outputFilePath, ranges.Select(it => new PlayRange((uint)it.Start, (uint)it.End)).ToList(), progress, ct);
                }
                else {
                    return await processor.CompressAsync(item.FilePath, outputFilePath, progress, ct);
                }
            });

            if (r?.Result == true) {
                Logger.Info(r.ToString()!);
                if (await MediaInfoDialog.ShowConvertResultAsync(_dialogService, "Saved", r, $"Video saved to:\n{outputFilePath}")) {
                    if (workFile != null) {
                        if (await _dialogService.ShowYesNo("Confirm", $"Do you want to replace the original file?\n{item.FilePath}\nwith the new file?\n{outputFilePath}")) {
                            // 作業ファイル(outputFilePath) を元のファイル(item.FilePath) に置き換える
                            FileUtil.SafeReplace(source: outputFilePath, destination: item.FilePath);
                        }
                    }
                    ExitEditorCommand.Execute();
                }
            }

            workFile?.Dispose();
        }
    }

    /**
     * メディアのメタ情報を取得して表示する。
     */
    private async void AnalyzeMedia() {
        if (ConvertModel.Analysis.Value != null) {
            await MediaInfoDialog.ShowAnalysisAsync(_dialogService, "Media Analysis", ConvertModel.Analysis.Value);
        }
    }

    /**
     * （デフォルト1秒）未満のゴミクズ範囲を除外する
     */
    private IList<TimeRange> StripScrubRanges(IList<TimeRange> srcList, long duration, long minSpanMs = 1000) {
        if (srcList.IsEmpty()) return srcList;
        srcList.TerminateRanges(duration);
        return srcList.Where(it => it.Span >= minSpanMs).ToList();
    }


    /**
     * FFMpegのパスを設定する
     */
    private async void SetupFFMpegPath() {
        var path = await FFMpegPathDialog.ShowAsync(_dialogService, _pageService.Window, _settingsService.FFMpegPath);
        if (path != null) {
            _settingsService.FFMpegPath = path;
        }
    }

    #endregion

    #region Key Command
    /**
     * キーコマンドのヘルプを表示する
     */
    private async void KeyCommandHelp() {
        await _dialogService.ShowMessage("Key Map", KeyCommandManager.Help());
    }
    #endregion

}