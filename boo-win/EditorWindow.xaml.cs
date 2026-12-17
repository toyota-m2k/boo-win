using BooWin.DI.contract;
using BooWin.model;
using BooWin.model.editor;
using BooWin.view.dialog;
using BooWin.view.page;
using BooWin.view.viewmodel;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.IO;

namespace BooWin;

/// <summary>
/// 動画編集ウィンドウ
/// 複数インスタンスの同時起動が可能。Windowごとに独立したDIスコープを持つ。
/// </summary>
public sealed partial class EditorWindow : Window {
    private readonly UtLog Logger = new UtLog("EditorWindow");
    public Frame RootFrame => _rootFrame;
    private readonly IServiceScope _scope;
    public IServiceProvider Services => _scope.ServiceProvider;
    /// <summary>
    /// 編集対象の動画ファイルパス（コマンドライン/ファイル関連付けから起動された場合）
    /// </summary>
    public EditorWindowViewModel ViewModel;

    public EditorWindow(IEditorItem item, List<Chapter>? chapters, EditSession? session = null, string? host = null) {
        _scope = App.CreateWindowScope();
        ViewModel = GetService<EditorWindowViewModel>();
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets/WindowIcon.ico"));
        AppWindow.Closing += AppWindow_Closing;
        Closed += OnClosed;
        GetService<IPageService>().Startup(this, RootFrame, typeof(EditorPage), this);
        ViewModel.WindowTitle.Subscribe(title => {
            this.Title = title;
        });
        ViewModel.SetTargetItem(item, chapters, session, host);
        ViewModel.ExitEditorCommand.Subscribe(ExitEditor);
    }


    //public EditorWindow() {
    //    _scope = App.CreateWindowScope();
    //    InitializeComponent();
    //    Closed += OnClosed;
    //    GetService<IPageService>().Startup(this, RootFrame, typeof(EditorPage), this);
    //    ViewModel.WindowTitle.Subscribe(title => {
    //        this.Title = title;
    //    });
    //}

    public T GetService<T>() where T : class {
        return Services.GetRequiredService<T>();
    }

    private bool _closeConfirmed = false;

    private void ExitEditor() {
        //ViewModel.CloseSession(keep: false);
        //_closeConfirmed = true;
        ConfirmClose(false);
    }
    private async void ConfirmClose(bool preferKeepSession) {
        if (!_closeConfirmed) {
            var dialogService = GetService<IDialogService>();
            if (dialogService.IsBusy) {
                // 既にダイアログ表示中なら、閉じるのをキャンセルする
                return;
            }
            if (!await ViewModel.ConfirmCloseAsync(preferKeepSession)) {
                return;
            }
            //var dialog = new EditorWindowDispositionDialog()
            //var r = await dialogService.Builder()
            //    .Title("Close Editor")
            //    .Content(new TextBlock {
            //        Text = "Do you want to keep the editing state to continue later?",
            //        TextWrapping = TextWrapping.Wrap
            //    })
            //    .PrimaryButton("Keep for Later", true, null)
            //    .SecondaryButton("Discard", false, null)
            //    .CloseButton("Cancel", false, null)
            //    .ShowAsync();
            //if (r == ContentDialogResult.None) {
            //    return;
            //}
            //ViewModel.CloseSession(keep: r == ContentDialogResult.Primary);
            _closeConfirmed = true;
        }
        // ウィンドウ破棄前にビジュアルツリーを外し、Win2D(CanvasControl) 等の Unloaded を
        // ウィンドウが有効なうちに走らせる（最後のウィンドウ終了時のネイティブ例外対策）
        _rootFrame.Content = null;
        ViewModel.TargetItem.Value?.Dispose();
        ViewModel.TargetItem.Value = null;
        Close();
    }

    private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args) {
        if (!_closeConfirmed) {
            args.Cancel = true;
            ConfirmClose(preferKeepSession: true);
            return;
        }
    }

    private void OnClosed(object sender, WindowEventArgs args) {
        Closed -= OnClosed;
        _rootFrame.Content = null;
        _scope.Dispose();
    }
}
