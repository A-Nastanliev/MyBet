using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MyBet.Application.Import;
using MyBet.Application.Update;
using MyBet.Infrastructure.Ollama;
using MyBet.WinUi.Messages;
using MyBet.WinUi.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class UpdateViewModel : ObservableObject, IRecipient<HomeFolderChangedMessage>
    {
        public ObservableCollection<UpdateLineItem> Lines { get; } = [];

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsIdle))]
        [NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
        public partial bool IsRunning { get; set; }

        public bool IsIdle => !IsRunning;

        [ObservableProperty]
        public partial bool HasRun { get; set; }

        [ObservableProperty]
        public partial bool IsIndeterminate { get; set; }

        [ObservableProperty]
        public partial double Progress { get; set; }

        [ObservableProperty]
        public partial double Maximum { get; set; }

        [ObservableProperty]
        public partial string StatusText { get; set; }

        [ObservableProperty]
        public partial string Summary { get; set; }

        private readonly IServiceScopeFactory _scopes;
        private readonly OllamaLifecycle _lifecycle;
        private CancellationTokenSource? _cts;
        private int _total;
        private int _imported;
        private int _needsReview;
        private int _duplicates;
        private int _failed;
        private int _alreadyScanned;
        private const string IdleStatus = "Reads new screenshots from the home folder.";

        public UpdateViewModel(IServiceScopeFactory scopes, OllamaLifecycle lifecycle)
        {
            _scopes = scopes;
            _lifecycle = lifecycle;

            Maximum = 1;
            StatusText = IdleStatus;
            Summary = "";

            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(HomeFolderChangedMessage message)
        {
            Lines.Clear();
            _total = 0;
            _imported = _needsReview = _duplicates = _failed = _alreadyScanned = 0;
            Progress = 0;
            Maximum = 1;
            Summary = "";
            StatusText = IdleStatus;
            HasRun = false;
        }

        [RelayCommand(CanExecute = nameof(CanUpdate))]
        private async Task UpdateAsync()
        {
            if (!_lifecycle.IsInstalled)
            {
                StatusText = "Ollama isn't installed. Open Settings to download it.";
                return;
            }

            Reset();
            IsRunning = true;
            IsIndeterminate = true;
            StatusText = "Starting Ollama and loading the model...";
            WeakReferenceMessenger.Default.Send(new IsUpdatingChangedMessage(true));

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var progress = new Progress<ImportProgress>(OnProgress);

            try
            {
                UpdateResult result;
                await using (var scope = _scopes.CreateAsyncScope())
                {
                    var update = scope.ServiceProvider.GetRequiredService<UpdateService>();
                    result = await Task.Run(() => update.RunAsync(progress, token), token);
                }

                StatusText = Describe(result);
            }
            catch (OperationCanceledException)
            {
                StatusText = _total == 0
                    ? "Cancelled."
                    : $"Cancelled after {Progress:0} of {_total}.";
            }
            catch (Exception ex)
            {
                StatusText = $"The update stopped: {ex.Message}";
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                IsIndeterminate = false;
                IsRunning = false;

                WeakReferenceMessenger.Default.Send(new IsUpdatingChangedMessage(false));
            }
        }

        [RelayCommand]
        private void Cancel() => _cts?.Cancel();

        private bool CanUpdate() => !IsRunning;

        private void OnProgress(ImportProgress progress)
        {
            _total = progress.Total;
            Maximum = Math.Max(progress.Total, 1);
            Progress = progress.Done;
            IsIndeterminate = false;
            StatusText = $"Checked {progress.Done} of {progress.Total}";

            var result = progress.Result;
            Tally(result.Outcome);

            if (result.Outcome != ImportOutcome.AlreadyScanned)
                Lines.Insert(0, ToLine(result));

            WeakReferenceMessenger.Default.Send(new ImportResultMessage(result));

            Summary = BuildSummary();
        }

        private void Reset()
        {
            Lines.Clear();
            _total = 0;
            _imported = _needsReview = _duplicates = _failed = _alreadyScanned = 0;
            Progress = 0;
            Maximum = 1;
            Summary = "";
            HasRun = true;
        }

        private void Tally(ImportOutcome outcome)
        {
            switch (outcome)
            {
                case ImportOutcome.Imported: _imported++; break;
                case ImportOutcome.NeedsReview: _needsReview++; break;
                case ImportOutcome.Duplicate: _duplicates++; break;
                case ImportOutcome.AlreadyScanned: _alreadyScanned++; break;
                default: _failed++; break;
            }
        }

        private string BuildSummary()
        {
            var parts = new List<string>();
            if (_imported > 0) parts.Add($"imported {_imported}");
            if (_needsReview > 0) parts.Add($"needs review {_needsReview}");
            if (_duplicates > 0) parts.Add($"duplicates {_duplicates}");
            if (_failed > 0) parts.Add($"failed {_failed}");
            if (_alreadyScanned > 0) parts.Add($"already scanned {_alreadyScanned}");

            if (parts.Count == 0) return "";

            var text = string.Join(", ", parts);
            return char.ToUpperInvariant(text[0]) + text[1..] + ".";
        }

        private string Describe(UpdateResult result) => result.Status switch
        {
            UpdateStatus.NoHomeFolder => "Choose a home folder first.",
            UpdateStatus.FolderMissing => $"The home folder no longer exists: {result.Folder}",
            _ => _total == 0
                ? "There are no screenshots in the home folder."
                : $"Finished. {_total} screenshots checked."
        };

        private static UpdateLineItem ToLine(ImportResult result)
        {
            var name = Path.GetFileName(result.FilePath);
            var issues = string.Join(" ", result.Issues);

            return result.Outcome switch
            {
                ImportOutcome.Imported =>
                    new UpdateLineItem(name, "\uE73E", "Imported", result.SlipId is null ? null : $"Slip {result.SlipId}"),
                ImportOutcome.NeedsReview =>
                    new UpdateLineItem(name, "\uE7BA", "Needs review", issues),
                ImportOutcome.Duplicate =>
                    new UpdateLineItem(name, "\uE8C8", "Duplicate", result.SlipId is null ? null : $"Already saved as {result.SlipId}"),
                _ =>
                    new UpdateLineItem(name, "\uE711", "Failed", issues)
            };
        }
    }
}