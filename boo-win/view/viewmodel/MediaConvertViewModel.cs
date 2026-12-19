using BooWin.DI.contract;
using BooWin.model.editor;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Media.ffmpeg;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Reactive.Bindings;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Threading.Tasks;

namespace BooWin.view.viewmodel;

public class MediaConvertViewModel {
    #region Type Definitions
    /**
     * ビットレート(bps)のラベルを生成するためのクラス
     */
    public record BitRateItem(uint Value) {
        public string Label => $"{Value / 1_000_000.0:0.#} Mbps";
        public override string ToString() => Label;
    }

    #endregion

    #region Converter Settings

    public ReactiveProperty<bool> UseFFMpeg = new(false);
    public ReactiveProperty<VideoResolution> Resolution = new(VideoResolution.HD);
    public int MaxLengthInPixel => ResolutionToLength(Resolution.Value);
    public ReactiveProperty<int> CRF = new(ImmediateScheduler.Instance, 23);
    public ReactiveProperty<string> CRFHint { get; } = new();
    public ReactiveProperty<Brush> CRFHintBrush { get; } = new();
    public ReactiveProperty<int> MaxFrameRate = new(30);
    public ReactiveProperty<uint> MaxBitRate = new(2_000_000);
    public ReactiveProperty<bool> AutoBitRate = new(true);
    public ReactiveProperty<PresetQuality> AutoQuality = new(PresetQuality.Std);
    public BitrateDirective MaxBitRateDirective => new BitrateDirective(AutoBitRate.Value, AutoQuality.Value, MaxBitRate.Value);
    public ReactiveProperty<VideoCodecOption> CodecOption = new(VideoCodecOption.NoChange);
    public ReactiveProperty<GGEncoder?> BestEncoder { get; } = new();
    public ReadOnlyReactiveProperty<GGEncoder> Encoder { get; }
    public ReadOnlyReactiveProperty<int> MinCRF { get; }

    #endregion

    #region View Properties

    public ReactiveProperty<IAnalysis?> Analysis { get; } = new();
    public ReactiveProperty<bool> ShowEditorPanel { get; } = new(true);
    public ObservableCollection<BitRateItem> BitRateList { get; } = [
        new(1_000_000), new(2_000_000), new(4_000_000), new(8_000_000), new(16_000_000)
    ];
    public ReactiveProperty<BitRateItem?> SelectedBitRate = new();
    public VideoResolution[] ResolutionList { get; } = Enum.GetValues<VideoResolution>();
    public VideoCodecOption[] CodecOptionList { get; } = Enum.GetValues<VideoCodecOption>();

    #endregion

    #region Commands

    public ReactiveCommand SaveAsCommand { get; } = new();
    public ReactiveCommand SaveSettingsAsDefaultCommand { get; } = new();
    public ReactiveCommand SetupFFMpegPathCommand { get; } = new();
    public ReactiveCommand HideEditorPanelCommand { get; } = new();
    public ReactiveCommand ShowEditorPanelCommand { get; } = new();
    public ReactiveCommand AnalyzeCommand { get; } = new();

    #endregion

    #region Initializer

    public MediaConvertViewModel(ISettingsService settingsService, IDialogService dialogService, IPageService pageService, IReactiveProperty<IEditorItem?> editorItemRef) {
        //_settingsService = settingsService;
        //_dialogService = dialogService;
        UseFFMpeg.Value = settingsService.UseFFMpeg;
        //MaxLengthInPixel.Value = settingsService.MaxLengthInPixel;
        Resolution.Value = LengthToResolution(settingsService.MaxLengthInPixel);
        CRF.Value = settingsService.CRF;
        MaxFrameRate.Value = settingsService.MaxFrameRate;
        MaxBitRate.Value = settingsService.MaxBitRate;
        CodecOption.Value = settingsService.OutputVideoCodec;

        Encoder = UseFFMpeg.CombineLatest(BestEncoder, (ffmpeg,best) => ffmpeg && best!=null ? best : GGEncoder.Software).ToReadOnlyReactiveProperty<GGEncoder>();
        MinCRF = Encoder.Select(enc => enc.MinCRF).ToReadOnlyReactiveProperty<int>();
        Observable.CombineLatest(editorItemRef, UseFFMpeg, (item, ffmpeg) => {
            if (item == null ) { 
                Analysis.Value = null;
            }
            else {
                Task.Run(async () => {
                    var processor = new MediaProcessor(ffmpeg);
                    var analysis = await processor.AnalyzeAsync(item.FilePath);
                    pageService.DispatcherQueue?.TryEnqueue(() => {
                        Analysis.Value = analysis;
                    });
                });
            }
            return System.Reactive.Unit.Default;
        }).Subscribe();

        MaxBitRate.Subscribe(v => SelectedBitRate.Value = FindOrAddBitRate(v));
        SelectedBitRate.Subscribe(item => {
            if (item != null) MaxBitRate.Value = item.Value;
        });

        SaveSettingsAsDefaultCommand.Subscribe(() => {
            settingsService.UseFFMpeg = UseFFMpeg.Value;
            //settingsService.MaxLengthInPixel = MaxLengthInPixel.Value;
            settingsService.MaxLengthInPixel = MaxLengthInPixel;
            settingsService.CRF = CRF.Value;
            settingsService.MaxFrameRate = MaxFrameRate.Value;
            settingsService.OutputVideoCodec = CodecOption.Value;
            settingsService.Save();
        });
        HideEditorPanelCommand.Subscribe(() => ShowEditorPanel.Value = false);
        ShowEditorPanelCommand.Subscribe(() => ShowEditorPanel.Value = true);

        Observable.CombineLatest(Encoder, CRF, CodecOption, Analysis, (enc, crf, codec, analysis) => {
            SupportedCodec supportedCodec = codec switch {
                VideoCodecOption.H264 => SupportedCodec.AVC,
                VideoCodecOption.H265 => SupportedCodec.HEVC,
                _ => analysis?.Video.CodecName.Contains("HEVC", StringComparison.OrdinalIgnoreCase) == true ? SupportedCodec.HEVC : SupportedCodec.AVC 
            };
            var (minCRF, maxCRF) = supportedCodec switch { 
                SupportedCodec.AVC => (enc.PracticalMinCRF, enc.PracticalMaxCRF),
                SupportedCodec.HEVC => (enc.HevcPracticalMinCRF, enc.HevcPracticalMaxCRF),
                _ => (enc.PracticalMinCRF, enc.PracticalMaxCRF)
            };
            if (crf == enc.MinCRF && !string.IsNullOrEmpty(enc.MinCRFDescription)) {
                CRFHint.Value = enc.MinCRFDescription;
                CRFHintBrush.Value = new SolidColorBrush(Colors.Red);
            }
            else if (crf < minCRF) {
                CRFHint.Value = "Excessive";
                CRFHintBrush.Value = new SolidColorBrush(Colors.Red);
            }
            else if (crf <= Math.Max(maxCRF-2, 23)) {
                CRFHint.Value = "Practical";
                CRFHintBrush.Value = new SolidColorBrush(Colors.Green);
            }
            else if (crf < maxCRF+3) {
                CRFHint.Value = "Compact";
                CRFHintBrush.Value = new SolidColorBrush(Colors.Blue);
            }
            else {
                CRFHint.Value = "Dreadful";
                CRFHintBrush.Value = new SolidColorBrush(Colors.Red);
            }
            return System.Reactive.Unit.Default;
        }).Subscribe();

        Task.Run(async () => {
            await pageService.IsReady.FirstAsync(it => it == true);
            var best = GGEncoder.BestEncoder;
            pageService.DispatcherQueue?.TryEnqueue(() => {
                BestEncoder.Value = best;
            });
        });

    }

    private int ResolutionToLength(VideoResolution res) {
        switch (res) {
            case VideoResolution.SD: return 720;
            default:
            case VideoResolution.HD: return 1280;
            case VideoResolution.FHD: return 1920;
            case VideoResolution.QHD: return 2560;
            case VideoResolution.UHD: return 3840;
        }
    }

    private VideoResolution LengthToResolution(int length) {
        if (length <= 720) return VideoResolution.SD;
        if (length <= 1280) return VideoResolution.HD;
        if (length <= 1920) return VideoResolution.FHD;
        if (length <= 2560) return VideoResolution.QHD;
        else return VideoResolution.UHD;
    }

    private BitRateItem FindOrAddBitRate(uint value) {
        var item = BitRateList.FirstOrDefault(it => it.Value == value);
        if (item != null) return item;
        item = new BitRateItem(value);
        int index = 0;
        while (index < BitRateList.Count && BitRateList[index].Value < value) index++;
        BitRateList.Insert(index, item);
        return item;
    }

    #endregion

    #region Save/Load Settings


    public EditConvertSettings ToSettings() {
        return new EditConvertSettings {
            UseFFMpeg = UseFFMpeg.Value,
            MaxLengthInPixel = MaxLengthInPixel,
            CRF = CRF.Value,
            MaxFrameRate = MaxFrameRate.Value,
            MaxBitRate = MaxBitRate.Value,
            AutoBitRate = AutoBitRate.Value,
            AutoQuality = AutoQuality.Value,
            CodecOption = CodecOption.Value,
        };
    }

    public void ApplySettings(EditConvertSettings settings) {
        UseFFMpeg.Value = settings.UseFFMpeg;
        Resolution.Value = LengthToResolution(settings.MaxLengthInPixel);
        CRF.Value = settings.CRF;
        MaxFrameRate.Value = settings.MaxFrameRate;
        MaxBitRate.Value = settings.MaxBitRate;
        AutoBitRate.Value = settings.AutoBitRate;
        AutoQuality.Value = settings.AutoQuality;
        CodecOption.Value = settings.CodecOption;
    }
    #endregion
}
