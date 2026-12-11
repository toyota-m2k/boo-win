using BooWin.DI.contract;
using Reactive.Bindings;

namespace BooWin.view.viewmodel; 
public class MainWindowViewModel {
    public ReactivePropertySlim<string> WindowTitle { get; } = new ReactivePropertySlim<string>($"ButlerDeck");

    public MainWindowViewModel(IAppConfigService config) {
#if DEBUG
        var ex = "(DBG)";
#else
        var ex = "";
#endif
        WindowTitle.Value = $"ButlerDeck {config.AppVersion} {ex}";
    }
}
