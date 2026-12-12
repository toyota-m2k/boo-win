using BooWin.DI.contract;
using Reactive.Bindings;

namespace BooWin.view.viewmodel; 
public class MainWindowViewModel {
    public ReactivePropertySlim<string> WindowTitle { get; } = new ReactivePropertySlim<string>($"ButlerDeck");

    public MainWindowViewModel(IAppConfigService config) {
        WindowTitle.Value = $"ButlerDeck {config.AppVersion}{config.MiscConfig}";
    }
}
