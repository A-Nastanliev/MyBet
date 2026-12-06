using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MyBet.Application.HomeFolder;
using MyBet.WinUi.Messages;
using MyBet.WinUi.Models;
using MyBet.WinUi.Services;
using System;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class HomeFolderViewModel : ObservableObject, IRecipient<IsUpdatingChangedMessage>
    {
        public TransientMessage Status { get; } = new(TimeSpan.FromSeconds(2));

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayFolder))]
        public partial string? HomeFolder { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanChangeFolder))]
        public partial bool IsUpdating { get; set; }

        public string DisplayFolder => HomeFolder ?? "Not set";

        public bool CanChangeFolder => !IsUpdating;

        private readonly IServiceScopeFactory _scopes;
        private readonly FolderPickerService _picker;
        private readonly DialogService _dialogs;

        public HomeFolderViewModel(IServiceScopeFactory scopes, FolderPickerService picker, DialogService dialogs)
        {
            _scopes = scopes;
            _picker = picker;
            _dialogs = dialogs;
            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(IsUpdatingChangedMessage message) => IsUpdating = message.Value;

        [RelayCommand]
        private async Task LoadAsync()
        {
            await using var scope = _scopes.CreateAsyncScope();
            var folders = scope.ServiceProvider.GetRequiredService<HomeFolderService>();
            HomeFolder = await folders.GetAsync();
        }

        [RelayCommand]
        private async Task ChangeFolderAsync()
        {
            Status.Clear();

            try
            {
                var picked = await _picker.PickAsync();
                if (picked is null) return;

                await using var scope = _scopes.CreateAsyncScope();
                var folders = scope.ServiceProvider.GetRequiredService<HomeFolderService>();

                var result = await folders.SetAsync(picked);

                if (result.Outcome == HomeFolderOutcome.ConfirmationRequired)
                {
                    var confirmed = await _dialogs.ConfirmAsync(
                        "Clear the database?",
                        $"Switching to {result.Folder} clears the database.",
                        "Clear database and switch");

                    if (!confirmed)
                    {
                        Status.Show("Cancelled. The home folder was not changed.");
                        return;
                    }

                    result = await folders.SetAsync(picked, wipeConfirmed: true);
                }

                Apply(result);
            }
            catch (Exception ex)
            {
                Status.Show($"Couldn't change the home folder: {ex.Message}", sticky: true);
            }
        }

        private void Apply(HomeFolderResult result)
        {
            if (result.Outcome is HomeFolderOutcome.Set or HomeFolderOutcome.Wiped)
            {
                HomeFolder = result.Folder;
                WeakReferenceMessenger.Default.Send(new HomeFolderChangedMessage(result.Folder));
            }

            switch (result.Outcome)
            {
                case HomeFolderOutcome.Wiped:
                    Status.Show("Home folder changed. The database was cleared.");
                    break;
                case HomeFolderOutcome.Unchanged:
                    Status.Show("That is already the home folder.");
                    break;
                case HomeFolderOutcome.NotFound:
                    Status.Show($"Folder not found: {result.Folder}", sticky: true);
                    break;
                default:
                    Status.Clear();
                    break;
            }
        }
    }
}