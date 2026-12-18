using BooWin.view.viewmodel;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.Collections.Specialized;
using System.Linq;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace BooWin.view.parts;

public sealed partial class LogView : UserControl {
    private LogViewModel ViewModel { get; }
    public LogView() {
        ViewModel = App.GetService<LogViewModel>();
        this.InitializeComponent();
    }

    public static double LogLevelToSliderValue(LogLevel level) => (double)level;
    public static string LogLevelToText(LogLevel level) => level.ToString();
    public void SetMinLogLevel(double value) => ViewModel.MinLogLevel.Value = (LogLevel)(int)value;

    private void OnLogMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) {
        if (e.Action != NotifyCollectionChangedAction.Add || ViewModel.StopScroll.Value) return;
        DispatcherQueue.TryEnqueue(() => {
            if (ViewModel.LogMessages.Count > 0) {
                logListView.ScrollIntoView(ViewModel.LogMessages[^1]);
            }
        });
    }

    private void OnCopyAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args) {
        var selected = logListView.SelectedItems.Cast<LogMessage>()
            .OrderBy(m => ViewModel.LogMessages.IndexOf(m));
        ViewModel.CopyToClipboard(selected);
        args.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) {
        (ViewModel.LogMessages as INotifyCollectionChanged).CollectionChanged += OnLogMessagesChanged;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) {
        (ViewModel.LogMessages as INotifyCollectionChanged).CollectionChanged -= OnLogMessagesChanged;
    }
}
