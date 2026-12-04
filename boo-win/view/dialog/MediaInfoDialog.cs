using BooWin.DI.contract;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace BooWin.view.dialog;

/**
 * IAnalysis または IConvertResult の内容を表形式で表示するダイアログ
 */
public sealed partial class MediaInfoDialog : ContentDialog {
    private readonly Grid _grid = new() { ColumnSpacing = 16, RowSpacing = 4 };
    private readonly int _valueColumns;

    private MediaInfoDialog(IAnalysis analysis) {
        _valueColumns = 1;
        SetupColumns();
        AddAnalysisRows([analysis]);
        Content = WrapContent(null);
    }

    private MediaInfoDialog(IConvertResult result, string? message) {
        _valueColumns = 2;
        SetupColumns();
        AddHeaderRow("", "Before", "After");
        AddAnalysisRows([result.Before, result.After]);
        Content = WrapContent(CreateResultHeader(result, message));
    }

    private void SetupColumns() {
        _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (int i = 0; i < _valueColumns; i++) {
            _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
    }

    private object WrapContent(UIElement? header) {
        var panel = new StackPanel { Spacing = 12, MinWidth = _valueColumns == 1 ? 320 : 480 };
        if (header != null) panel.Children.Add(header);
        panel.Children.Add(_grid);
        return new ScrollViewer {
            Content = panel,
            MaxHeight = 560,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
    }

    private static UIElement CreateResultHeader(IConvertResult result, string? message) {
        var panel = new StackPanel { Spacing = 4 };
        var status = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        status.Children.Add(new FontIcon {
            Glyph = result.Result ? "\uE930" : "\uEA39",
            FontSize = 18,
            Foreground = (Brush)Application.Current.Resources[result.Result ? "SystemFillColorSuccessBrush" : "SystemFillColorCriticalBrush"],
        });
        status.Children.Add(new TextBlock {
            Text = result.Result ? "Completed" : "Failed",
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        });
        panel.Children.Add(status);
        if (!string.IsNullOrEmpty(message)) {
            panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        }
        if (result.Exception != null) {
            panel.Children.Add(new TextBlock {
                Text = result.Exception.Message,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
                Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"],
            });
        }
        return panel;
    }

    private void AddAnalysisRows(IAnalysis[] list) {
        AddSectionRow("General");
        AddRow("File Size", list.Select(a => a.IsEmpty ? "-" : FormatSize(a.Size)));
        AddRow("Duration", list.Select(a => a.IsEmpty ? "-" : FormatDuration(a.Duration)));
        AddRow("Creation Date", list.Select(a => a.CreationDate?.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss") ?? "-"));

        AddSectionRow("Video");
        if (list.All(a => a.Video.IsEmpty)) {
            AddRow("", list.Select(_ => "No video stream"));
        }
        else {
            var v = list.Select(a => a.Video).ToArray();
            AddRow("Codec", v.Select(x => Or(x, x.CodecName)));
            AddRow("Profile", v.Select(x => Or(x, x.Profile)));
            AddRow("Resolution", v.Select(x => Or(x, $"{x.Width} x {x.Height}")));
            AddRow("Frame Rate", v.Select(x => Or(x, $"{x.FrameRate.ToString("0.##", CultureInfo.InvariantCulture)} fps")));
            AddRow("Bit Rate", v.Select(x => Or(x, FormatBitRate(x.BitRate))));
            AddRow("Duration", v.Select(x => Or(x, FormatDuration(x.Duration))));
        }

        AddSectionRow("Audio");
        if (list.All(a => a.Audio.IsEmpty)) {
            AddRow("", list.Select(_ => "No audio stream"));
        }
        else {
            var a = list.Select(x => x.Audio).ToArray();
            AddRow("Codec", a.Select(x => Or(x, x.CodecName)));
            AddRow("Profile", a.Select(x => Or(x, x.Profile)));
            AddRow("Channels", a.Select(x => Or(x, x.Channels.ToString())));
            AddRow("Sample Rate", a.Select(x => Or(x, $"{x.SampleRate:N0} Hz")));
            AddRow("Bit Rate", a.Select(x => Or(x, FormatBitRate(x.BitRate))));
            AddRow("Duration", a.Select(x => Or(x, FormatDuration(x.Duration))));
        }
    }

    private static string Or(IMediaInfo info, string value) {
        if (info.IsEmpty) return "-";
        return string.IsNullOrEmpty(value) ? "-" : value;
    }

    private int NextRow() {
        _grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        return _grid.RowDefinitions.Count - 1;
    }

    private void AddHeaderRow(params string[] headers) {
        var row = NextRow();
        for (int i = 0; i < headers.Length; i++) {
            var tb = new TextBlock { Text = headers[i], FontWeight = FontWeights.SemiBold };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, i);
            _grid.Children.Add(tb);
        }
    }

    private void AddSectionRow(string title) {
        var row = NextRow();
        var tb = new TextBlock {
            Text = title,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)Application.Current.Resources["AccentTextFillColorPrimaryBrush"],
            Margin = new Thickness(0, row == 0 ? 0 : 8, 0, 0),
        };
        Grid.SetRow(tb, row);
        Grid.SetColumnSpan(tb, _valueColumns + 1);
        _grid.Children.Add(tb);
    }

    private void AddRow(string label, System.Collections.Generic.IEnumerable<string> values) {
        var row = NextRow();
        var labelText = new TextBlock {
            Text = label,
            Margin = new Thickness(12, 0, 0, 0),
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        };
        Grid.SetRow(labelText, row);
        _grid.Children.Add(labelText);
        int col = 1;
        foreach (var value in values) {
            var tb = new TextBlock { Text = value, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, col++);
            _grid.Children.Add(tb);
        }
    }

    private static string FormatSize(long size) {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double v = size;
        int i = 0;
        while (v >= 1024 && i < units.Length - 1) {
            v /= 1024;
            i++;
        }
        return i == 0 ? $"{size} {units[i]}" : $"{v:F1} {units[i]} ({size:N0} B)";
    }

    private static string FormatBitRate(long bps) {
        if (bps <= 0) return "-";
        if (bps >= 1_000_000) return $"{bps / 1_000_000.0:F2} Mbps";
        if (bps >= 1_000) return $"{bps / 1_000.0:F0} kbps";
        return $"{bps} bps";
    }

    private static string FormatDuration(TimeSpan d) {
        return d.TotalHours >= 1 ? d.ToString(@"h\:mm\:ss\.fff") : d.ToString(@"m\:ss\.fff");
    }

    public static async Task ShowAsync(IDialogService dialogService, string title, IAnalysis analysis) {
        await dialogService
            .Builder(new MediaInfoDialog(analysis))
            .Title(title)
            .ShowConfirm();
    }

    public static async Task ShowAsync(IDialogService dialogService, string title, IConvertResult result, string? message = null) {
        var r = await dialogService
            .Builder(new MediaInfoDialog(result, message))
            .Title(title)
            .CloseButton("Ok", isDefault:true, onClick:null)
            .PrimaryButton("Play", isDefault:false, onClick: (_,e) => {
                e.Cancel = true;
                FileUtil.OpenWithAssociatedApp(result.After.FilePath);
            })
            .SecondaryButton("Exit Editor", isDefault:false, onClick:null)
            .ShowAsync();
        if (r == ContentDialogResult.Secondary) {
            dialogService.PageService.DispatcherQueue?.TryEnqueue(() => {
                dialogService.PageService.Window?.Close();
            });
        }
    }
}
