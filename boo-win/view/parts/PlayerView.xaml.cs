using BooWin.view.viewmodel;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Reactive.Linq;
using System.Threading;
using Windows.Media.Playback;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace BooWin.view.parts;

public sealed partial class PlayerView : UserControl {
    private static readonly UtLog Logger = new UtLog("PlayerView");

    #region ViewModel DependencyProperty
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(
            nameof(ViewModel),
            typeof(PlayerViewModel),
            typeof(PlayerView),
            new PropertyMetadata(null, OnViewModelChanged));

    public PlayerViewModel? ViewModel {
        get => (PlayerViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
    private static void OnViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        if (d is PlayerView view) {
            view.Rebind();
        }
    }
    #endregion

    //private readonly IClientService _clientService = App.GetService<IClientService>();

    public PlayerView() {
        InitializeComponent();
    }

    private void OnPlayerContainerSizeChanged(object sender, SizeChangedEventArgs e) {
        UpdatePlayerSize(ViewModel?.PlayerAngle.Value ?? RotationAngle.None);
    }

    private void UpdatePlayerSize(RotationAngle angle) {
        var width = PlayerContainer.ActualWidth;
        var height = PlayerContainer.ActualHeight;
        if (angle == RotationAngle.Rotate90 || angle == RotationAngle.Rotate270) {
            (width, height) = (height, width);
        }
        mPlayerElement.Width = width;
        mPlayerElement.Height = height;
        Canvas.SetLeft(mPlayerElement, (PlayerContainer.ActualWidth - width) / 2);
        Canvas.SetTop(mPlayerElement, (PlayerContainer.ActualHeight - height) / 2);
    }

    private MediaPlayer? mInternalPlayer = null;
    private MediaPlaybackSession? mSession = null;
    private DisposableCollection mBinding = new DisposableCollection();
    private DispatcherTimer? mTrackingTimer = null;

    private void OnLoaded(object sender, RoutedEventArgs e) {
        if (mInternalPlayer == null) {
            mInternalPlayer = new MediaPlayer();
            mInternalPlayer.CommandManager.IsEnabled = false;   // SMTC からの意図しない Pause 要求を受け付けない
            mSession = mInternalPlayer.PlaybackSession;
            mPlayerElement.SetMediaPlayer(mInternalPlayer);
        }
        Rebind();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) {
        Unbind();
        mPlayerElement.SetMediaPlayer(null);
        mInternalPlayer?.Dispose();
        mInternalPlayer = null;
        mSession = null;
    }

    /**
     * MediaPlayerとViewModelの接続を解除する。
     */
    private void Unbind() {
        mTrackingTimer?.Stop();
        mTrackingTimer = null;
        mBinding.Dispose();                    // 全購読・イベントハンドラを解除
        mBinding = new DisposableCollection();
    }

    /**
     * MediaPlayer と ViewModel を接続する。
     */
    private void Rebind() {
        Unbind();
        var vm = ViewModel;
        var player = mInternalPlayer;
        var session = mSession;
        if (vm == null || player == null || session == null) return;

        mTrackingTimer = new DispatcherTimer() {
            Interval = TimeSpan.FromMilliseconds(100),
        };
        mTrackingTimer.Tick += (s, e) => {
            UpdatePlayingPosition();
        };

        var uiContext = SynchronizationContext.Current;
        mBinding
            .Add(GenericDisposable.Create(
            () => {
                session.PlaybackStateChanged += vm.OnPlaybackStateChanged;
                session.NaturalDurationChanged += vm.OnNaturalDurationChanged;
                session.PositionChanged += vm.OnPlaybackPositionChanged;
                player.MediaFailed += vm.OnMediaFailed;
                player.MediaEnded += vm.OnMediaEnded;

                //session.BufferingStarted += (s, e) => vm.Logger.Info($"BufferingStarted {s.Position}");
                //session.BufferingEnded += (s, e) => vm.Logger.Info($"BufferingEnded {s.Position}");
                //session.BufferingProgressChanged += (s, e) => vm.Logger.Info($"Buffering {s.BufferingProgress:P0}");
                //session.DownloadProgressChanged += (s, e) => vm.Logger.Info($"Download {s.DownloadProgress:P0}");
            },
            () => {
                session.PlaybackStateChanged -= vm.OnPlaybackStateChanged;
                session.NaturalDurationChanged -= vm.OnNaturalDurationChanged;
                session.PositionChanged -= vm.OnPlaybackPositionChanged;
                player.MediaFailed -= vm.OnMediaFailed;
                player.MediaEnded -= vm.OnMediaEnded;
            }),

            vm.PlayerAngle
                .ObserveOn(vm.UIContext)
                .Subscribe(angle => {
                    mPlayerRotation.Angle = (double)angle;
                    UpdatePlayerSize(angle);
                }),
            vm.SourceMediaItem.Subscribe(item => {
                var url = item!=null ? vm.GetItemUrl(item) : null;
                if (url != null) {
                    player.AutoPlay = vm.AutoPlay.Value;
                    player.SetUriSource(url);
                    vm.LoadChapter(item);
                }
                else {
                    Logger.Debug("SourceMediaItem: cleared to null");
                    player.Pause();
                    player.Source = null;
                    vm.LoadChapter(null);   // clear
                }
            }),
        vm.IsPlaying.ObserveOn(vm.UIContext).Subscribe(isPlaying => {
            if (isPlaying) {
                mTrackingTimer?.Start();
            }
            else {
                mTrackingTimer?.Stop();
                UpdatePlayingPosition();
            }
        }),
        vm.PlayCommand.Subscribe(_ => {
            Logger.Debug("Play by command.");
            // 再生を開始しようとしている位置が無効区間なら、次の有効区間を探し、
            // 現在位置より後ろに有効区間がなければ、先頭（の有効位置）から再生を始める。
            if (mSession != null) {
                var pos = (long)Math.Round(mSession.Position.TotalMilliseconds);
                var chapter = vm.ChapterModel.GetChapterAt(pos);
                if (chapter != null && !chapter.Enabled) {
                    chapter = vm.ChapterModel.NextEnabledChapter(pos);
                    if (chapter == null) {
                        pos = vm.ChapterModel.FirstEnabledPosition();
                        SeekTo(pos);
                    }
                }
            }
            //vm.MediaEnded.Value = false;
            player.Play();
        }),
        vm.PauseCommand.Subscribe(_ => {
            Logger.Debug("Paused by command.");
            player.Pause();
        }),
        vm.PlayerSeekToCommand.Subscribe(SeekTo),
        vm.RelativePlayerSeekCommand.Subscribe(pos => {
            if (mSession!=null) {
                var newPos = (long)Math.Round(mSession.Position.TotalMilliseconds) + pos;
                SeekTo(newPos);
            }
        }),
        vm.ChapterModel.ChapterList.Subscribe((_) => {
            if (mSession != null) {
                var pos = (long)Math.Round(mSession.Position.TotalMilliseconds);
                var chapter = vm.ChapterModel.GetChapterAt(pos);
                vm.ChapterModel.CurrentChapter.Value = null;
                vm.ChapterModel.CurrentChapter.Value = chapter;
            }
        }) );
        vm.PlaySpeedCommand.Subscribe(speed => {
            if (mSession != null && mSession.IsSupportedPlaybackRateRange(speed,speed)) {
                mSession.PlaybackRate = speed;
            }
        });
    }
    private void SeekTo(long pos) {
        var vm = ViewModel;
        if (mSession != null && vm!=null && mInternalPlayer!=null) {
            var duration = (long)Math.Floor(mSession.NaturalDuration.TotalMilliseconds);
            pos = Math.Clamp(pos, 0, duration);
            mSession.Position = TimeSpan.FromMilliseconds(pos);
            vm.PlayerPosition.Value = pos;
            if (pos == duration) {
                vm.OnMediaEnded(mInternalPlayer, this);
            }
            var chapter = vm.ChapterModel.GetChapterAt(pos);
            vm.ChapterModel.CurrentChapter.Value = chapter;
        }
    }


    private void UpdatePlayingPosition() {
        var viewModel = ViewModel;
        if (viewModel != null && mSession != null && mInternalPlayer != null) {

            //viewModel.Logger.Info($"{DateTime.Now:HH:mm:ss.fff} State={mSession.PlaybackState} Pos={mSession.Position} " +
            //        $"Buf={mSession.BufferingProgress:P0} DL={mSession.DownloadProgress:P0} " +
            //        $"Size={mSession.NaturalVideoWidth}x{mSession.NaturalVideoHeight}");

            var pos = (long)Math.Round(mSession.Position.TotalMilliseconds);
            var chapter = viewModel.ChapterModel.GetChapterAt(pos);
            if (chapter != null && !chapter.Enabled) {
                chapter = viewModel.ChapterModel.NextEnabledChapter(pos);
                if (chapter != null) {
                    pos = chapter.Position;
                    mSession.Position = TimeSpan.FromMilliseconds(pos);
                }
                else {
                    mInternalPlayer.Pause();
                    viewModel.OnMediaEnded(mInternalPlayer, this);
                }
            }
            viewModel.PlayerPosition.Value = pos;
            viewModel.ChapterModel.CurrentChapter.Value = chapter;
        }
    }

    private void OnPlayerTapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e) {
        ViewModel?.TogglePlay();
        //var viewModel = ViewModel;
        //if (viewModel == null) return;
        //if (viewModel.IsPlaying.Value) {
        //    viewModel.PauseCommand.Execute();
        //}
        //else {
        //    viewModel.PlayCommand.Execute();
        //}
    }

    #region Show/Hide Control Panel

    private void OnControlPanelMouseEnter(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) {
        ViewModel?.OnControlPanelMouseEnter();
        e.Handled = true;
    }

    private void OnControlPanelMouseLeave(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) {
        ViewModel?.OnControlPanelMouseLeave();
        e.Handled = true;
    }

    private void OnPointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) {
        ViewModel?.ActivateControlPanel();
        e.Handled = true;
    }

    private void OnControlPanelMouseMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) {
        e.Handled = true;
    }

    #endregion

}



