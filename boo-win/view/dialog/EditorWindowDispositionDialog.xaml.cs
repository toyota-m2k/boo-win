using BooWin.DI.contract;
using BooWin.model.editor;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Reactive.Bindings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace BooWin.view.dialog;

public sealed partial class EditorWindowDispositionDialog : ContentDialog {
    private ObservableCollection<EditSession> Sessions { get; }
    private bool SessionListNotEmpty { get; }
    private readonly IEditSessionStore _store;
    private ReactiveProperty<EditSession?> SelectedSession { get; } = new();
    private bool PreferKeepSession;

    public EditorWindowDispositionDialog(IEditSessionStore store, List<EditSession> sessions, bool preferKeepSession) {
        _store = store;
        Sessions = new ObservableCollection<EditSession>(sessions);
        SessionListNotEmpty = !sessions.IsEmpty();
        PreferKeepSession = preferKeepSession;
        InitializeComponent();

        SelectedSession.CombineLatest(ResultProperty, (session, result) => (session, result))
            .Subscribe(tuple => {
                var (session, result) = tuple;
                if (result == DialogResult.OpenNext) {
                    IsPrimaryButtonEnabled = session != null;
                }
                else {
                    IsPrimaryButtonEnabled = true;
                }
            });

        ResultProperty.Subscribe(res => {
            if (res==DialogResult.OpenNext && SelectedSession.Value==null && Sessions.Count>0) {
                SelectedSession.Value = Sessions[0];
            }
        });
    }


    private void OnItemDoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e) {
        if (!IsPrimaryButtonEnabled) return;
        ResultProperty.Value = DialogResult.OpenNext;
        Cancelled = false;
        Hide();
    }

    /// <summary>
    /// 編集中セッション一覧ダイアログを表示する
    /// </summary>
    /// <param name="onlyIfAny">true: セッションが１件もなければ表示しない</param>
    /// <returns>開くセッションのリスト（キャンセル時は空）</returns>
    public static async Task<(DialogResult result, EditSession? sessions)?> ShowAsync(IDialogService dialogService, IEditSessionStore store, EditSession currentSession, bool preferKeepSession) {
        var sessions = store.List().Where(it=>it.SessionId != currentSession.SessionId).ToList();
        var dialog = new EditorWindowDispositionDialog(store, sessions, preferKeepSession);
        await dialogService
            .Builder(dialog)
            .ShowAsync();
        if (dialog.Cancelled) return null;
        return (dialog.Result, dialog.SelectedSession.Value);
    }

    public enum DialogResult {
        Close_KeepSession,
        Close_EndSession,
        OpenNext,
    }
    public bool Cancelled = true;

    public DialogResult Result => ResultProperty.Value;
    public ReactiveProperty<DialogResult> ResultProperty { get; } = new ReactiveProperty<DialogResult>(DialogResult.Close_EndSession);

    private void OnCloseButtonClicked(ContentDialog sender, ContentDialogButtonClickEventArgs args) {
        Cancelled = true;
    }

    private void OnPrimaryButtonClicked(ContentDialog sender, ContentDialogButtonClickEventArgs args) {
        Cancelled = false;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) {
        ResultProperty.Value = 
            PreferKeepSession ? 
                DialogResult.Close_KeepSession : 
                Sessions.Count > 0 ? 
                    DialogResult.OpenNext : 
                    DialogResult.Close_EndSession;
    }
}
