using Microsoft.UI;
using System;
using System.Threading.Tasks;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace MyBet.WinUi.Services
{
    public sealed class FolderPickerService
    {
        private WindowId? _windowId;

        public void Attach(WindowId windowId) => _windowId = windowId;

        public async Task<string?> PickAsync()
        {
            if (_windowId is not { } windowId)
                throw new InvalidOperationException("No window attached to the folder picker.");

            var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
            picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, Win32Interop.GetWindowFromWindowId(windowId));

            var folder = await picker.PickSingleFolderAsync();
            return folder?.Path;
        }
    }
}