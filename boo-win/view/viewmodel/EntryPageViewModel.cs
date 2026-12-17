using BooWin.client;
using BooWin.DI.contract;
using BooWin.model;
using BooWin.model.editor;
using BooWin.model.google;
using BooWin.view.dialog;
using io.github.toyota32k.BooLib.Utils;
using Reactive.Bindings;
using Reactive.Bindings.TinyLinq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BooWin.view.viewmodel; 

public class EntryPageViewModel {
    private readonly UtLog Logger = new UtLog("EntryPageViewModel");
    private readonly ISettingsService _settingsService;
    private readonly IMainThreadService _mainThreadService;
    private readonly IDialogService _dialogService;
    private readonly IPageService _pageService;
    private readonly IClientService _clientService;
    private readonly IAppConfigService _appConfigService;
    private readonly IEditSessionStore _sessionStore;

    public ObservableCollection<PeerHost> HostList { get; }
    public ReactiveProperty<PeerHost?> CurrentHost { get; } = new();
    public ReactiveProperty<bool> IsHostAvailable { get; } = new(false);
    public ReactiveProperty<bool> AutoStartPlayer { get; } = new(false);
    public bool FirstTime { get; set; } = true;
    public ReactiveProperty<bool> IsBusy { get; } = new(false);

    public ReadOnlyReactiveProperty<bool> CanOpenPlayerPage { get; }

    public ReactiveCommand AddHostCommand { get; } = new();
    public ReactiveCommand DiscoverHostCommand { get; } = new();
    public ReactiveCommand<PeerHost> DeleteHostCommand { get; } = new();
    public ReactiveCommand<PeerHost> EditHostCommand { get; } = new();
    public ReactiveCommand GotoPlayerPageCommand { get; } = new();
    public ReactiveCommand OpenEditorCommand { get; } = new();
    public ReactiveCommand OpenGooglePhotoCommand { get; } = new();
    public ReactiveCommand OpenSelectedSessionsCommand { get; } = new();
    public ReactiveCommand DeleteSelectedSessionsCommand { get; } = new();
    public ReactiveCommand<EditSessionListItem> DeleteSessionCommand { get; } = new();

    public EditSessionList Sessions { get; } = new();
    public ReactiveProperty<bool> HasSelectedSessions { get; } = new(false);
    public ReactiveProperty<bool> CanOpenSelectedSessions { get; } = new(false);
    public ReactiveProperty<bool> HasSessions { get; } = new(false);
    private List<EditSession> _selectedSessions = new();

    //private bool HostListModified = false;

    public EntryPageViewModel(
        ISettingsService settingsService, 
        IMainThreadService mainThreadService,
        IDialogService dialogService,
        IPageService pageService,
        IClientService clientService,
        IAppConfigService appConfigService,
        IEditSessionStore sessionStore
        ) {
        _appConfigService = appConfigService;
        _sessionStore = sessionStore;
        _settingsService = settingsService;
        _mainThreadService = mainThreadService;
        _dialogService = dialogService;
        _pageService = pageService;
        _clientService = clientService;

        AddHostCommand.Subscribe(AddHost);
        DiscoverHostCommand.Subscribe(DiscoverPeer);
        DeleteHostCommand.Subscribe(DeleteHost);
        EditHostCommand.Subscribe(EditHost);
        GotoPlayerPageCommand.Subscribe(GotoPlayerPage);
        OpenEditorCommand.Subscribe(OpenEditor);
        OpenGooglePhotoCommand.Subscribe(OpenGooglePhoto);
        OpenSelectedSessionsCommand.Subscribe(() => _ = OpenSessionsAsync(_selectedSessions.ToList()));
        DeleteSelectedSessionsCommand.Subscribe(() => DeleteSessions(_selectedSessions.ToList()));
        DeleteSessionCommand.Subscribe(item => DeleteSessions(new[] { item.Session }));

        CurrentHost.Value = _settingsService.CurrentHost;
        CanOpenPlayerPage = CurrentHost.CombineLatest(IsHostAvailable, (host,a) => host != null && a).ToReadOnlyReactiveProperty();
        CurrentHost.Subscribe(CheckHostAvailability);

        HostList = new ObservableCollection<PeerHost>(settingsService.Hosts);

        AutoStartPlayer.Value = settingsService.AutoStartPlayer;
        AutoStartPlayer.Subscribe(v => {
            _settingsService.AutoStartPlayer = v;
            _settingsService.Save();
        });
    }

    public async void DiscoverPeer() {
        var peer = await DiscoverPeerDialog.Discover(_dialogService);
        if (peer != null) {
            if (!HostList.Any(it => it.Address == peer.Address)) {
                HostList.Add(peer);
                //HostListModified = true;
            }
        }
    }

    public void Save() {
        _settingsService.UpdateHostList(HostList, CurrentHost.Value);
        _settingsService.Save();
        //HostListModified = false;
    }
    
    private void DeleteHost(PeerHost host) {
        HostList.Remove(host);
        //HostListModified = true;
    }

    private async void EditHost(PeerHost host) {
        var modified = await EditHostDialog.EditHost(_dialogService, host);
        if (modified != null) {
            var i = HostList.IndexOf(host);
            if (i >= 0) {
                HostList[i] = modified;
                //HostListModified = true;
            }
        }
    }

    public async void AddHost() {
        var modified = await EditHostDialog.NewHost(_dialogService);
        if (modified != null) {
            HostList.Add(modified);
            //HostListModified = true;
        }
    }

    public void GotoPlayerPage() {
        if (CurrentHost.Value != null && CanOpenPlayerPage.Value) {
            Save();
            _pageService.GoToPlayerPage();
        }
    }

    private CancellationTokenSource? previousTask = null;
    public void CheckHostAvailability(PeerHost? host) {
        lock (this) {
            if (previousTask != null) {
                previousTask.Cancel();
                previousTask = null;
            }
        }
        IsHostAvailable.Value = false;
        if (host != null) {
            var tcs = new CancellationTokenSource();
            lock (this) {
                previousTask = tcs;
            }
            Task.Run(async () => {
                if (await _clientService.CheckHostAvailabilityAsync(host)) {
                    if (!tcs.IsCancellationRequested) {
                        _mainThreadService.Run(() => {
                            IsHostAvailable.Value = true;
                        });
                    }
                }
            }, tcs.Token);
        }
    }

    private async void OpenEditor() {
        var win = _pageService.Window;
        if (win==null) {
            Logger.Error("Window is null");
            return;
        }
        var path = await FileOpenPickerBuilder
            .Create(win)
            .AddFileType("Video", ".mp4", ".mov", "mkv")
            .AddFileType("Audio", ".mp3", "m4a")
            .SetIdentifier("OpenFileToEdit")
            .PickAsync();
        if (path != null) {
            //var item = await FileMediaItem.FromPath(path);
            //if (item == null) {
            //    await _dialogService.ShowMessage("Error", "Failed to open file.");
            //    return;
            //}
            //App.OpenEditorWindow(item);
            await App.RegisterToEditSessionStore(new List<string>{ path });
        }
    }

    public void RefreshSessions() {
        Sessions.Synchronize(_sessionStore.List());
        HasSessions.Value = Sessions.Count > 0;
    }

    public void SetSelectedSessions(IEnumerable<EditSessionListItem> sessions) {
        _selectedSessions = sessions.Select(item => item.Session).ToList();
        HasSelectedSessions.Value = _selectedSessions.Count > 0;
        CanOpenSelectedSessions.Value = _selectedSessions.Count > 0 && _selectedSessions.All(it => it.IsValid);
    }

    private void DeleteSessions(IEnumerable<EditSession> sessions) {
        foreach (var session in sessions) {
            _sessionStore.Delete(session.SessionId, deleteCache: App.FindEditorWindow(session.SessionId) == null);
        }
    }

    ///// <summary>
    ///// 編集中セッションの一覧を表示し、選択されたセッションを EditorWindow で開く
    ///// </summary>
    //public async Task ShowEditSessionsAsync(bool onlyIfAny) {
    //    var sessions = await EditSessionListDialog.ShowAsync(_dialogService, _sessionStore, onlyIfAny);
    //    await OpenSessionsAsync(sessions);
    //}

    private async Task OpenSessionsAsync(IEnumerable<EditSession> sessions) {
        var failed = new List<string>();
        IsBusy.Value = true;
        try {
            foreach (var session in sessions) {
                if (!await App.OpenEditorSession(session)) {
                    failed.Add(session.Name);
                }
            }
        } finally {
            IsBusy.Value = false;
        }

        if (failed.Count > 0) {
            await _dialogService.ShowMessage("Error", "Failed to open:\n" + string.Join("\n", failed));
        }
    }

    private GooglePhotosPickerService? _googlePhotos;

    private async void OpenGooglePhoto() {
        _googlePhotos ??= new GooglePhotosPickerService(Path.Combine(_appConfigService.AppDataPath, "google"));
        var service = _googlePhotos;

        // 認証 → セッション作成 → ブラウザで Picker を開き、選択完了をポーリング
        List<GooglePhotosPickerService.PickedMediaItem>? items = null;
        string? sessionId = null;
        Exception? error = null;
        await DownloadProgressDialog.ShowAsync(_dialogService, "Google Photo", "Sign in and select a video in the browser.",
            async (token, _) => {
                try {
                    await service.AuthorizeAsync(token);
                    var session = await service.CreateSessionAsync(token);
                    sessionId = session.Id;
                    await Windows.System.Launcher.LaunchUriAsync(new Uri(session.PickerUri.TrimEnd('/') + "/autoclose"));
                    await service.WaitForSelectionAsync(session, token);
                    items = await service.ListMediaItemsAsync(session.Id, token);
                    return true;
                }
                catch (OperationCanceledException) {
                    throw;
                }
                catch (Exception ex) {
                    Logger.Error(ex);
                    error = ex;
                    return false;
                }
            });
        if (sessionId != null) {
            _ = service.DeleteSessionAsync(sessionId);
        }
        if (error != null) {
            await _dialogService.ShowMessage("Error", error.Message);
            return;
        }
        if (items == null) {
            return; // canceled
        }
        var videos = items.Where(it => it.IsVideo && it.MediaFile != null).ToList();
        if (videos.Count == 0) {
            await _dialogService.ShowMessage("Google Photo", "No video was selected.");
            return;
        }

        //if (videos.Count == 1) {
        //    var picked = videos[0];
        //    var hash = GooglePhotoSessionId(picked);
        //    // 編集中セッションがあれば、ダウンロードせずに復元する
        //    var opened = App.FindEditorWindow(hash);
        //    if (opened != null) {
        //        opened.Activate();
        //        return;
        //    }
        //    var session = _sessionStore.Find(hash);
        //    if (session != null && session.IsValid) {
        //        IsBusy.Value = true;
        //        try {
        //            await App.OpenEditorSession(session);
        //        } finally {
        //            IsBusy.Value = false;
        //        }
        //        return;
        //    }
        //    var item = await DownloadGooglePhotoAsync(service, picked);
        //    if (item != null) {
        //        App.OpenEditorWindow(item);
        //    }
        //    return;
        //}

        IEditorItem? single = null;
        // 複数選択：すべてダウンロードして編集中リストに登録し、一覧から１件ずつ編集する
        foreach (var picked in videos) {
            var hash = GooglePhotoSessionId(picked);
            if (App.FindEditorWindow(hash) != null) continue;
            var session = _sessionStore.Find(hash);
            if (session != null && session.IsValid) continue;
            var item = await DownloadGooglePhotoAsync(service, picked);
            if (item == null) break;   // キャンセル or エラー
            _sessionStore.Save(EditSession.FromItem(item));
            single = item;
        }
        if (videos.Count==1 && single!=null) {
            App.OpenEditorWindow(single);
        }
        //await ShowEditSessionsAsync(onlyIfAny: true);
    }

    private static string GooglePhotoSessionId(GooglePhotosPickerService.PickedMediaItem picked) {
        return HashBuilder.MD5.Append("google-photo").Append(picked.Id).Build().AsHexString;
    }

    private async Task<CacheMediaItem?> DownloadGooglePhotoAsync(GooglePhotosPickerService service, GooglePhotosPickerService.PickedMediaItem picked) {
        var filename = picked.MediaFile!.Filename;
        var ext = Path.GetExtension(filename).TrimStart('.').ToLowerInvariant();
        if (string.IsNullOrEmpty(ext)) ext = "mp4";
        var path = Path.Combine(_appConfigService.CachePath, $"{GooglePhotoSessionId(picked)}.{ext}");
        var result = await DownloadProgressDialog.ShowAsync(_dialogService, "Download", filename,
            (token, progress) => service.DownloadAsync(picked, path, token, progress));
        if (!result) return null;
        var mediaItem = new MediaItem {
            Id = picked.Id,
            Name = Path.GetFileNameWithoutExtension(filename),
            Size = new FileInfo(path).Length,
            Type = ext,
            Media = "v",
            DateInUnixTime = picked.CreateTime.ToUnixTimeMilliseconds(),
        };
        return CacheMediaItem.Create(path, mediaItem, EditSourceKind.Google);
    }
}
