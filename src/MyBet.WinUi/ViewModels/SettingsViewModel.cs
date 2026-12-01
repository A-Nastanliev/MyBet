using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using MyBet.Infrastructure.Ollama;
using MyBet.WinUi.Settings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private const string OllamaDownloadUrl = "https://ollama.com/download";

        private readonly OllamaModelCatalog _catalog;
        private readonly OllamaLifecycle _lifecycle;
        private readonly IOptionsMonitor<OllamaOptions> _options;
        private CancellationTokenSource? _savedCts;

        public SettingsViewModel(
            OllamaModelCatalog catalog,
            OllamaLifecycle lifecycle,
            IOptionsMonitor<OllamaOptions> options)
        {
            _catalog = catalog;
            _lifecycle = lifecycle;
            _options = options;
            StatusMessage = "";
        }

        public ObservableCollection<OllamaModelInfo> Models { get; } = [];

        public bool IsOllamaAvailable => !IsOllamaMissing;

        private string ActiveModel => _options.CurrentValue.Model;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial OllamaModelInfo? SelectedModel { get; set; }

        [ObservableProperty]
        public partial bool IsLoading { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOllamaAvailable))]
        public partial bool IsOllamaMissing { get; set; }

        [ObservableProperty]
        public partial bool IsSavedVisible { get; set; }

        [ObservableProperty]
        public partial string StatusMessage { get; set; }

        [RelayCommand]
        private async Task LoadModelsAsync()
        {
            IsLoading = true;
            StatusMessage = "";

            try
            {
                var found = await TryListModelsAsync();

                if (found is null)
                {
                    if (!_lifecycle.IsInstalled)
                    {
                        ClearModels();
                        IsOllamaMissing = true;
                        return;
                    }

                    IsOllamaMissing = false;
                    StatusMessage = "Starting Ollama...";

                    try
                    {
                        await _lifecycle.EnsureServerAsync();
                    }
                    catch (Exception ex)
                    {
                        ClearModels();
                        StatusMessage = $"Couldn't start Ollama: {ex.Message}";
                        return;
                    }

                    found = await TryListModelsAsync();
                }

                IsOllamaMissing = false;

                if (found is null)
                {
                    ClearModels();
                    StatusMessage = "Can't reach Ollama. Start it, then press Refresh.";
                    return;
                }

                Models.Clear();
                foreach (var model in found) Models.Add(model);

                SelectedModel = Models.FirstOrDefault(m => IsSameModel(m.Name, ActiveModel));

                StatusMessage = found.Count == 0
                    ? "Ollama is running, but no models are installed."
                    : SelectedModel is null
                        ? $"The current model '{ActiveModel}' is not installed."
                        : "";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task OpenDownloadPageAsync() =>
            await Windows.System.Launcher.LaunchUriAsync(new Uri(OllamaDownloadUrl));

        [RelayCommand(CanExecute = nameof(CanSave))]
        private void Save()
        {
            GuiSettingsFile.SaveModel(App.DataDirectory, SelectedModel!.Name);
            StatusMessage = "";
            _ = FlashSavedAsync();
        }

        private bool CanSave() => SelectedModel is not null;

        private async Task FlashSavedAsync()
        {
            _savedCts?.Cancel();
            _savedCts = new CancellationTokenSource();
            var token = _savedCts.Token;

            IsSavedVisible = true;

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(3), token);
                IsSavedVisible = false;
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task<IReadOnlyList<OllamaModelInfo>?> TryListModelsAsync()
        {
            try
            {
                return await _catalog.ListAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
            {
                return null;
            }
        }

        private void ClearModels()
        {
            Models.Clear();
            SelectedModel = null;
        }

        private static bool IsSameModel(string installed, string wanted) =>
            installed == wanted || installed == (wanted.Contains(':') ? wanted : wanted + ":latest");
    }
}