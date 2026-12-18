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

    // private string? _host;      // 未使用: boo-protocol 経由で取得した動画をセッションに保存する際に使用する。--> すべてがSessionベースになったら不要になるはず。
    //private List<Chapter>? _initialChapters;    // 
    //private IDisposable? _autoSaveSubscription; // SetTargetItem での Subscirbe を解除するため
    //private bool _sessionClosed = false;        // Windowが閉じられた後に SaveSession() が呼ばれるのを防ぐためのフラグ

    //  編集セッションが保存されているか
    public bool HasSession => _session != null;     // すべてセッションベースになったら不要のはず


    public ReactivePropertySlim<IEditorItem?> TargetItem { get; } = new ReactivePropertySlim<IEditorItem?>();
    public ReadOnlyReactivePropertySlim<string> WindowTitle { get; }
    public PlayerViewModel PlayerModel { get; private set; }
    public MediaConvertViewModel ConvertModel { get; private set; }
    //public List<Chapter> OrgChapters { get; private set; } = new();
    //public string? OutputFilePath { get; private set; }
    public ReactiveCommand ExitEditorCommand { get; } = new();
    public ReactiveCommand HelpCommand { get; } = new ReactiveCommand();
    public EditorKeyCommand KeyCommandManager { get; }


    public string? SourceFilePath => (TargetItem.Value as IEditorItem)?.FilePath;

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

    public void SetTargetItem(IEditorItem item, EditSession session) {
        TargetItem.Value = item;
        _session = session;
        // _host = session?.Host ?? host;
        //OrgChapters = session?.OrgChapters ?? initialChapters ?? new List<Chapter>();
        //_initialChapters = session?.Chapters ?? OrgChapters;
        if (session?.Convert != null) {
            ConvertModel.ApplySettings(session.Convert);
        }
        PlayerModel.SetSource(item);
        //_autoSaveSubscription?.Dispose();
        //_autoSaveSubscription = Observable.Merge(
        //        PlayerModel.ChapterModel.ChapterList.Select(_ => System.Reactive.Unit.Default),
        //        ConvertModel.SettingsChanged)
        //    .Throttle(TimeSpan.FromSeconds(1))
        //    .Subscribe(_ => AutoSaveSession());
    }

    #region Edit Session

    //private void AutoSaveSession() {
    //    //if (_session==null) return;
    //    if (_session == null || !PlayerModel.ChapterModel.IsDirty) return;
    //    SaveSession();
    //}

    /// <summary>
    /// 現在の編集状態をセッションファイルに保存する
    /// </summary>
    public void SaveSession() {
        if (TargetItem.Value is not IEditorItem item) return;
        lock (this) {
            //if (_sessionClosed) return;
            var session = _session; // ?? EditSession.FromItem(item, _host);
            if (session == null) return;
            //session.OrgChapters = OrgChapters;
            if (PlayerModel.ChapterModel.IsDirty) {
                session.Chapters = PlayerModel.ChapterModel.ChapterList.Value.ToList();
            }
            session.Convert = ConvertModel.ToSettings();
            _sessionStore.Save(session);
            //_session = session;
        }
    }

    /// <summary>
    /// ウィンドウを閉じるときに呼ぶ。keep=true ならセッションを残し、false ならセッションとキャッシュを破棄する。
    /// </summary>
    public void CloseSession(bool keep) {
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

    #endregion

    #region IItemService implementation

    /**
     * Chapter情報は、EditSession が保持している
     */
    public Task<List<Chapter>> LoadChapterAsync(IMediaItem item) {
        return Task.FromResult(_session?.Chapters ?? new List<Chapter>());
    }

    /**
     * PlayerViewModel から、SetSource() のタイミングで呼ばれるが、Editorの場合は、自力でセッションとして保存するので、ここでは何もしない。
     */
    public Task<bool> SaveChapterAsync(IMediaItem item, List<Chapter> chapters) {
        return Task.FromResult(true);
    }

    public Uri? GetItemUrl(IMediaItem item, string cmdName = "item") {
        if (item is IEditorItem editorItem) {
            return new Uri(Path.GetFullPath(editorItem.FilePath));
        }
        else {
            return null;
        }
    }

    #endregion


    /**
     * （デフォルト1秒）未満のゴミクズ範囲を除外する
     */
    public IList<TimeRange> StripScrubRanges(IList<TimeRange> srcList, long duration, long minSpanMs=1000) {
        if (srcList.IsEmpty()) return srcList;
        srcList.TerminateRanges(duration);
        return srcList.Where(it => it.Span >= minSpanMs).ToList();
    }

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

    private async void SetupFFMpegPath() {
        var path = await FFMpegPathDialog.ShowAsync(_dialogService, _pageService.Window, _settingsService.FFMpegPath);
        if (path != null) {
            _settingsService.FFMpegPath = path;
        }
    }

    private async void KeyCommandHelp() {
        await _dialogService.ShowMessage("Key Map", KeyCommandManager.Help());
    }

    private async void AnalyzeMedia() {
        if (ConvertModel.Analysis.Value!=null) {
            await MediaInfoDialog.ShowAnalysisAsync(_dialogService, "Media Analysis", ConvertModel.Analysis.Value);
        }
    }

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

    private async Task<bool> OpenSession(EditSession? session) {
        if (session == null || !session.IsValid) return false;
        IEditorItem? item = session.SourceKind == EditSourceKind.File
            ? await FileMediaItem.FromPath(session.FilePath)
            : CacheMediaItem.Create(session.FilePath, session.Item, session.SourceKind);
        if (item == null) return false;
        SetTargetItem(item, session);
        return true;
    }
}