using BooWin.DI.contract;
using io.github.toyota32k.BooLib.Utils;
using Reactive.Bindings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text;
using Windows.ApplicationModel.DataTransfer;

namespace BooWin.view.viewmodel;

public class LogMessage {
    public LogLevel Level { get; }
    public string Message { get; }
    public LogMessage(LogLevel level, string message) {
        Level = level;
        Message = message;
    }
}

public class LogViewModel : IUtLogger {
    private const int STATUS_MAX_LINES = 500; // 最大行数
    private readonly ObservableCollection<LogMessage> _logMessages = new();
    private readonly VisibleLogCollection _visibleLogMessages = new();
    public ReadOnlyObservableCollection<LogMessage> LogMessages { get; }
    public ReactiveProperty<LogLevel> MinLogLevel { get; } = new(LogLevel.VERBOSE);
    private readonly IMainThreadService _mainThreadService;
    public ReactivePropertySlim<bool> StopScroll = new(false);
    public ReactiveCommandSlim ClearCommand = new();
    public ReactiveCommandSlim CopyCommand = new();

    public LogViewModel(IMainThreadService mainThreadService) {
        LogMessages = new ReadOnlyObservableCollection<LogMessage>(_visibleLogMessages);
        _mainThreadService = mainThreadService;
        MinLogLevel.Subscribe(level => _mainThreadService.Run(() =>
            _visibleLogMessages.ReplaceAll(_logMessages.Where(log => log.Level >= level))));
        ClearCommand.Subscribe(ClearLog);

        CopyCommand.Subscribe(() => {
            // _logMessages を改行区切りの文字列に変換
            var sb = _visibleLogMessages.Aggregate(new StringBuilder(), (acc, log) => {
                acc.AppendLine($"[{log.Level}] {log.Message}");
                return acc;
            });
            // クリップボードにコピー
            var dataPackage = new DataPackage();
            dataPackage.SetText(sb.ToString());
            Clipboard.SetContent(dataPackage);
        });
    }

    public void Output(LogLevel level, string message) {
        _mainThreadService.Run(() => {
            // ログを追加
            var log = new LogMessage(level, message);
            _logMessages.Add(log);
            if (log.Level >= MinLogLevel.Value) {
                _visibleLogMessages.Add(log);
            }

            // 行数が STATUS_MAX_LINES を超えた場合、古いログを削除
            while (_logMessages.Count > STATUS_MAX_LINES) {
                var oldest = _logMessages[0];
                _logMessages.RemoveAt(0);
                _visibleLogMessages.Remove(oldest);
            }
        });
    }

    public void CopyToClipboard(IEnumerable<LogMessage> messages) {
        var sb = new StringBuilder();
        foreach (var log in messages) {
            sb.AppendLine($"[{log.Level}] {log.Message}");
        }
        var dataPackage = new DataPackage();
        dataPackage.SetText(sb.ToString());
        Clipboard.SetContent(dataPackage);
    }

    public void ClearLog() {
        _mainThreadService.Run(() => {
            _logMessages.Clear();
            _visibleLogMessages.Clear();
        });
    }

    private sealed class VisibleLogCollection : ObservableCollection<LogMessage> {
        public void ReplaceAll(IEnumerable<LogMessage> messages) {
            Items.Clear();
            foreach (var message in messages) {
                Items.Add(message);
            }
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}
