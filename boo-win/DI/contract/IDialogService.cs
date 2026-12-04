using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using Windows.Foundation;

namespace BooWin.DI.contract;

public interface IDialogBuilder {
    IDialogBuilder Content(object content);
    IDialogBuilder Title(string title);
    IDialogBuilder PrimaryButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick);
    IDialogBuilder SecondaryButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick);
    IDialogBuilder CloseButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick);
    IDialogBuilder OnClose(Action? onClose);
    IDialogBuilder Customize(Action<ContentDialog> customize);

    // OKボタンだけのダイアログを表示する
    // PrimaryButton/SecondaryButton/CloseButtonは無視
    Task ShowConfirm();

    // OK/Cancelボタンのダイアログを表示する
    // PrimaryButton/SecondaryButton/CloseButtonは無視
    Task<bool> ShowOkCancel(bool okAsDefault = true);

    // Yes/Noボタンのダイアログを表示する
    // PrimaryButton/SecondaryButton/CloseButtonは無視
    Task<bool> ShowYesNo(bool yesAsDefault = true);
    
    // カスタムダイアログを表示する
    Task<ContentDialogResult> ShowAsync();
}

public interface IDialogService {
    XamlRoot XamlRoot { get; }
    bool IsBusy { get; }    // ダイアログ表示中かどうか
    IDialogBuilder Builder(ContentDialog? dlg=null);

    // MessageBox
    Task ShowMessage(string title, string message);
    Task<bool> ShowOkCancel(string title, string message, bool okAsDefault = true);
    Task<bool> ShowYesNo(string title, string message, bool yesAsDefault = true);

    Task<string?> ShowInputText(string title, string message="", string initialText = "", string placeholder = "", bool acceptEmptyString=false);
    Task<string?> ShowInputPassword(string title, string message = "", string initialText = "", string placeholder = "", bool acceptEmptyString = false);

    IPageService PageService { get; }
}
