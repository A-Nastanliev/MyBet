using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;

namespace MyBet.WinUi.Services
{
    public class DialogService
    {
        private Window? _window;

        public void Attach(Window window) => _window = window;

        public async Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText = "Cancel")
        {
            if (_window?.Content is not FrameworkElement root || root.XamlRoot is null)
                throw new InvalidOperationException("DialogService is not attached to a loaded window.");

            var dialog = new ContentDialog
            {
                XamlRoot = root.XamlRoot,
                RequestedTheme = root.ActualTheme,
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = confirmText,
                CloseButtonText = cancelText,
                DefaultButton = ContentDialogButton.Close
            };

            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
    }
}