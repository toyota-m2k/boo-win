using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System;
using System.IO;
using Windows.Graphics;

namespace BooWin;

public sealed partial class LogWindow : Window {
    private static LogWindow? _instance;

    private LogWindow() {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets/WindowIcon.ico"));
        AppWindow.Resize(new SizeInt32(1000, 600));
        Closed += OnClosed;
    }

    internal static void Show() {
        _instance ??= new LogWindow();
        if (_instance.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter) {
            presenter.Restore();
        }
        _instance.Activate();
    }

    internal static void CloseCurrent() {
        _instance?.Close();
    }

    private void OnClosed(object sender, WindowEventArgs args) {
        Closed -= OnClosed;
        Content = null;
        _instance = null;
    }
}
