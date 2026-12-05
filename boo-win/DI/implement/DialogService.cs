using BooWin.DI.contract;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using Windows.Foundation;

namespace BooWin.DI.implement;

class DialogBuilder : IDialogBuilder {
    enum DialogType {
        Confirm, // OK
        OkCancel, // OK Cancel
        YesNo, // Yes No
        Custom, // Custom buttons
    }

    //DialogType _dialogType = DialogType.Custom;

    ContentDialog Dialog;
    DialogService Owner;
    //public DialogBuilder(XamlRoot xamlRoot) {
    //    Dialog =  new ContentDialog();
    //    Dialog.XamlRoot = xamlRoot;
    //}
    public DialogBuilder(DialogService owner, ContentDialog dlg) {
        Owner = owner;
        Dialog = dlg;
        Dialog.XamlRoot = owner.XamlRoot;
    }

    public IDialogBuilder Title(string title) {
        Dialog.Title = title;
        return this;
    }

    public IDialogBuilder Content(object content) {
        Dialog.Content = content;
        return this;
    }

    public IDialogBuilder PrimaryButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick) {
        Dialog.PrimaryButtonText = text;
        if (isDefault) {
            Dialog.DefaultButton = ContentDialogButton.Primary;
        }
        if (onClick != null) {
            Dialog.PrimaryButtonClick += onClick;
        }
        return this;
    }
    
    public IDialogBuilder SecondaryButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick) {
        Dialog.SecondaryButtonText = text;
        if (isDefault) {
            Dialog.DefaultButton = ContentDialogButton.Secondary;
        }
        if (onClick != null) {
            Dialog.SecondaryButtonClick += onClick;
        }
        return this;
    }

    public IDialogBuilder CloseButton(string text, bool isDefault, TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? onClick) {
        Dialog.CloseButtonText = text;
        if (isDefault) {
            Dialog.DefaultButton = ContentDialogButton.Close;
        }
        if (onClick != null) {
            Dialog.CloseButtonClick += onClick;
        }
        return this;
    }

    public IDialogBuilder Customize(Action<ContentDialog> customize) {
        customize(Dialog);
        return this;
    }

    public IDialogBuilder OnClose(Action? onClose) {
        if (onClose != null) {
            Dialog.Closed += (s, e) => onClose();
        }
        return this;
    }


    public async Task<ContentDialogResult> ShowAsync() {
        Owner.ActiveDialog = Dialog;
        try {
            return await Dialog.ShowAsync();
        } finally {
            Owner.ActiveDialog = null;
        }
    }

    public async Task ShowConfirm() {
        CloseButton("OK", true, null);
        await ShowAsync();
    }

    public async Task<bool> ShowOkCancel(bool okAsDefault = true) {
        PrimaryButton("OK", okAsDefault, null);
        CloseButton("Cancel", !okAsDefault, null);
        var result = await ShowAsync();
        return result == ContentDialogResult.Primary;
    }

    public async Task<bool> ShowYesNo(bool yesAsDefault = true) {
        PrimaryButton("Yes", yesAsDefault, null);
        CloseButton("No", !yesAsDefault, null);
        var result = await ShowAsync();
        return result == ContentDialogResult.Primary;
    }
}

public class DialogService : IDialogService {
    private IPageService _pageService;
    private IMainThreadService _mainThreadService;
    public XamlRoot XamlRoot => _pageService.XamlRoot;

    public IPageService PageService => _pageService;
    public ContentDialog? ActiveDialog = null;
    public bool IsBusy => ActiveDialog != null;

    public DialogService(IPageService pageService, IMainThreadService mainThreadService) {
        _pageService = pageService;
        _mainThreadService = mainThreadService;
    }

    public IDialogBuilder Builder(ContentDialog? dlg=null) {
        dlg = dlg ?? new ContentDialog();
        return new DialogBuilder(this, dlg);
    }

    public async Task ShowMessage(string title, string message) {
        await _mainThreadService.Run(async () => {
            var textBox = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            await Builder(null)
                .Title(title)
                .Content(textBox)
                .ShowConfirm();
        });
    }

    public async Task<bool> ShowOkCancel(string title, string message, bool okAsDefault = true) {
        return await _mainThreadService.Run(async () => {
            var textBox = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            return await Builder()
                .Title(title)
                .Content(textBox)
                .ShowOkCancel(okAsDefault);
        });
    }

    public async Task<bool> ShowYesNo(string title, string message, bool yesAsDefault = true) {
        return await _mainThreadService.Run(async () => {
            var textBox = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            return await Builder()
                .Title(title)
                .Content(textBox)
                .ShowYesNo(yesAsDefault);
        });
    }

    public async Task<string?> ShowInputText(string title, string message="", string initialText = "", string placeholder = "", bool acceptEmptyString=false) {
        return await _mainThreadService.Run(async () => {
            var textBox = new TextBox { Text = initialText, AcceptsReturn = false, PlaceholderText = placeholder };
            object content = textBox;
            if (!string.IsNullOrEmpty(message)) {
                content = new StackPanel {
                    Children = {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    textBox
                }
                };
            }
            var result = await Builder()
                .Title(title)
                .Content(content)
                .PrimaryButton("OK", true, null)
                .CloseButton("Cancel", false, null)
                .Customize(dialog => {
                    if (!acceptEmptyString) {
                        // 空文字では OK を押せないようにする
                        dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(textBox.Text);
                        textBox.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(textBox.Text);
                    }
                })
                .ShowAsync();
            if (result == ContentDialogResult.Primary) {
                return textBox.Text;
            }
            return null;
        });
    }
    public async Task<string?> ShowInputPassword(string title, string message = "", string initialText = "", string placeholder = "", bool acceptEmptyString = false) {
        return await _mainThreadService.Run(async () => {
            var textBox = new PasswordBox { Password = initialText, PlaceholderText = placeholder };
            object content = textBox;
            if (!string.IsNullOrEmpty(message)) {
                content = new StackPanel {
                    Children = {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    textBox
                }
                };
            }
            var result = await Builder()
                .Title(title)
                .Content(content)
                .PrimaryButton("OK", true, null)
                .CloseButton("Cancel", false, null)
                .Customize(dialog => {
                    if (!acceptEmptyString) {
                        // 空文字では OK を押せないようにする
                        dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(textBox.Password);
                        textBox.PasswordChanged += (_, _) => dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(textBox.Password);
                    }
                })
                .ShowAsync();
            if (result == ContentDialogResult.Primary) {
                return textBox.Password;
            }
            return null;
        });
    }
}
