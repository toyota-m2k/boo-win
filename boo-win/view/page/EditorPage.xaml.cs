using BooWin.view.viewmodel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace BooWin.view.page; 
/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class EditorPage : Page {
    public EditorWindow? OwnerWindow { get; private set; }
    public EditorWindowViewModel? ViewModel => OwnerWindow?.ViewModel;

    public EditorPage() {
        InitializeComponent();

        // プレーヤーや、AVControlPanel の何もないところをクリックすると、
        // Window直下の(EditorRootより上位の)ScrollViewer がフォーカスをとってしまい、
        // そのあと、KeyCommandManagerの処理が呼ばれなくなる現象が発生。
        // いろいろ試したが、EditorRootの親にUserControl (x:Name=FocusCatcher)を配置し、
        // ここがクリックされたとき（※）に、自分自身にフォーカスを移動する処理を追加することで現象回避。
        // ※
        // 実際には、EditorRootの上に乗っているビューがクリックされていて、それらがフォーカスをとらないとき、
        // 最上位のIsTabStopのビューである、ScrollViewerにフォーカスが移動する模様。
        // ならば、FocusCather.IsTabStop = true にすれば、フォーカスが受け取れるのでは？と思ったが、
        // なぜか、無視されて、ScrollViewerがフォーカスをとってしまう。窮余の策として、この変なコードを入れている。
        //   
        FocusCatcher.PointerPressed += (s, e) => {
            FocusCatcher.Focus(FocusState.Pointer);
            e.Handled = true;
        };
    }

    private void OnShowLogClick(object sender, RoutedEventArgs e) {
        App.ShowLogWindow();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e) {
        base.OnNavigatedTo(e);
        if (e.Parameter is EditorWindow window) {
            OwnerWindow = window;
            ViewModel?.PlayerModel.KeyCommandManager.Attach(FocusCatcher);
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e) {
        base.OnNavigatedFrom(e);
        ViewModel?.PlayerModel.KeyCommandManager.Disable();
    }
}
