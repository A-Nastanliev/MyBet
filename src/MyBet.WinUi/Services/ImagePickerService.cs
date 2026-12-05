using Microsoft.UI;
using MyBet.Application.Import;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace MyBet.WinUi.Services
{
    public sealed class ImagePickerService
    {
        private WindowId? _windowId;

        public void Attach(WindowId windowId) => _windowId = windowId;

        public async Task<IReadOnlyList<string>> PickImagesAsync()
        {
            if (_windowId is not { } windowId)
                throw new InvalidOperationException("No window attached to the image picker.");

            var picker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.Thumbnail,
                SuggestedStartLocation = PickerLocationId.PicturesLibrary
            };

            foreach (var extension in ImageExtensions.Supported)
                picker.FileTypeFilter.Add(extension);

            InitializeWithWindow.Initialize(picker, Win32Interop.GetWindowFromWindowId(windowId));

            var files = await picker.PickMultipleFilesAsync();
            return files.Select(f => f.Path).ToList();
        }
    }
}