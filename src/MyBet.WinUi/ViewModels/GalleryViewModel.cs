using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MyBet.Application.Copy;
using MyBet.Application.HomeFolder;
using MyBet.Application.Import;
using MyBet.WinUi.Messages;
using MyBet.WinUi.Models;
using MyBet.WinUi.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class GalleryViewModel : ObservableObject, IRecipient<HomeFolderChangedMessage>, IRecipient<IsUpdatingChangedMessage>
    {
        public TransientMessage Status { get; } = new();

        public ObservableCollection<SlipImageItem> Images { get; } = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddImagesCommand))]
        public partial string? HomeFolder { get; set; }

        [ObservableProperty]
        public partial bool IsLoading { get; set; }

        [ObservableProperty]
        public partial bool IsEmpty { get; set; }

        [ObservableProperty]
        public partial string EmptyMessage { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddImagesCommand))]
        public partial bool IsUpdating { get; set; }

        private readonly IServiceScopeFactory _scopes;
        private readonly ImagePickerService _picker;

        public GalleryViewModel(IServiceScopeFactory scopes, ImagePickerService picker)
        {
            _scopes = scopes;
            _picker = picker;
            EmptyMessage = "";

            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(IsUpdatingChangedMessage message) => IsUpdating = message.Value;

        public void Receive(HomeFolderChangedMessage message) => _ = ReloadAsync(message.Value);

        [RelayCommand]
        private async Task LoadAsync()
        {
            await using var scope = _scopes.CreateAsyncScope();
            var folders = scope.ServiceProvider.GetRequiredService<HomeFolderService>();

            await ReloadAsync(await folders.GetAsync());
        }

        [RelayCommand(CanExecute = nameof(CanAddImages))]
        private async Task AddImagesAsync()
        {
            Status.Clear();

            try
            {
                var picked = await _picker.PickImagesAsync();
                if (picked.Count == 0) return;

                CopyResult result;
                await using (var scope = _scopes.CreateAsyncScope())
                {
                    var copy = scope.ServiceProvider.GetRequiredService<CopyService>();
                    result = await copy.CopyFilesAsync(picked);
                }

                var failed = result.CountOf(CopyOutcome.Failed);
                Status.Show(Describe(result), sticky: failed > 0);

                if (result.Status == CopyStatus.Done)
                    await ReloadAsync(HomeFolder);
            }
            catch (Exception ex)
            {
                Status.Show($"Couldn't add images: {ex.Message}", sticky: true);
            }
        }

        private bool CanAddImages() => HomeFolder is not null && !IsUpdating;

        private async Task ReloadAsync(string? folder)
        {
            HomeFolder = folder;

            if (folder is null)
            {
                Show([], "Choose a home folder to see your screenshots.");
                return;
            }

            if (!Directory.Exists(folder))
            {
                Show([], $"The home folder no longer exists: {folder}");
                return;
            }

            IsLoading = true;

            try
            {
                var files = await Task.Run(() => Directory.EnumerateFiles(folder)
                    .Where(ImageExtensions.IsImage)
                    .Order(StringComparer.OrdinalIgnoreCase)
                    .ToList());

                Show(files, "No screenshots here yet. Use + to add some.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Show([], "");
                Status.Show($"Couldn't read the home folder: {ex.Message}", sticky: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void Show(IReadOnlyList<string> files, string emptyMessage)
        {
            Images.Clear();
            foreach (var file in files)
                Images.Add(new SlipImageItem(file));

            IsEmpty = Images.Count == 0;
            EmptyMessage = emptyMessage;
        }

        private static string Describe(CopyResult result)
        {
            switch (result.Status)
            {
                case CopyStatus.NoHomeFolder:
                    return "Choose a home folder first.";
                case CopyStatus.HomeFolderMissing:
                    return $"The home folder no longer exists: {result.Location}";
                case CopyStatus.Done:
                    break;
                default:
                    return "Nothing was added.";
            }

            var added = result.CountOf(CopyOutcome.Copied) + result.CountOf(CopyOutcome.Renamed);
            var skipped = result.CountOf(CopyOutcome.SkippedSameContent);
            var failed = result.CountOf(CopyOutcome.Failed);

            var parts = new List<string> { $"Added {added}" };
            if (skipped > 0) parts.Add($"skipped {skipped} already in the folder");
            if (failed > 0) parts.Add($"{failed} failed");

            return string.Join(", ", parts) + ".";
        }
    }
}