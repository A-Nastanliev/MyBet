using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Options;
using MyBet.Infrastructure.Ollama;
using MyBet.WinUi.Messages;
using MyBet.WinUi.Models;
using MyBet.WinUi.Settings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class ModelViewModel : ObservableObject, IRecipient<IsUpdatingChangedMessage>
    {
        public TransientMessage Saved { get; } = new(TimeSpan.FromSeconds(1));

        public ObservableCollection<OllamaModelInfo> Models { get; } = [];

        public bool IsOllamaAvailable => !IsOllamaMissing;

        private string ActiveModel => _options.CurrentValue.Model;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanEdit))]
        public partial bool IsUpdating { get; set; }

        public bool CanEdit => !IsUpdating;

        [ObservableProperty]
        public partial OllamaModelInfo? SelectedModel { get; set; }

        [ObservableProperty]
        public partial bool IsLoading { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOllamaAvailable))]
        public partial bool IsOllamaMissing { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
        public partial string StatusMessage { get; set; }

        public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

        private const string OllamaDownloadUrl = "https://ollama.com/download";
        private readonly OllamaModelCatalog _catalog;
        private readonly OllamaLifecycle _lifecycle;
        private readonly IOptionsMonitor<OllamaOptions> _options;
        private bool _isPopulating;

        public ModelViewModel(OllamaModelCatalog catalog, OllamaLifecycle lifecycle, IOptionsMonitor<OllamaOptions> options)
        {
            _catalog = catalog;
            _lifecycle = lifecycle;
            _options = options;
            StatusMessage = "";
            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(IsUpdatingChangedMessage message) => IsUpdating = message.Value;

        partial void OnSelectedModelChanged(OllamaModelInfo? value)
        {
            if (_isPopulating || value is null || IsUpdating) return;

            try
            {
                ModelSettingsFile.Save(GuiSettingsFile.PathFor(App.DataDirectory), value.Name);
                StatusMessage = "";
                Saved.Show("Saved");
            }
            catch (Exception ex)
            {
                StatusMessage = $"Couldn't save the model: {ex.Message}";
            }
        }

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

                _isPopulating = true;
                try
                {
                    Models.Clear();
                    foreach (var model in found) Models.Add(model);

                    SelectedModel = Models.FirstOrDefault(m => m.Matches(ActiveModel));
                }
                finally
                {
                    _isPopulating = false;
                }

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
            _isPopulating = true;
            try
            {
                Models.Clear();
                SelectedModel = null;
            }
            finally
            {
                _isPopulating = false;
            }
        }
    }
}