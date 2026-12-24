using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MyBet.Application.Review;
using MyBet.Domain.Entities;
using MyBet.Domain.Enums;
using MyBet.WinUi.Messages;
using MyBet.WinUi.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class ReviewViewModel : ObservableObject, IRecipient<ReviewRequestedMessage>
    {
        [ObservableProperty]
        public partial bool IsOpen { get; set; }

        [ObservableProperty]
        public partial bool HasItems { get; set; }

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        [ObservableProperty]
        public partial string PositionText { get; set; }

        [ObservableProperty]
        public partial string FileName { get; set; }

        [ObservableProperty]
        public partial Uri? ImageUri { get; set; }

        [ObservableProperty]
        public partial bool HasImage { get; set; }

        [ObservableProperty]
        public partial bool IsImageMissing { get; set; }

        [ObservableProperty]
        public partial string SlipId { get; set; }

        [ObservableProperty]
        public partial string Stake { get; set; }

        [ObservableProperty]
        public partial string TotalOdds { get; set; }

        [ObservableProperty]
        public partial string Payout { get; set; }

        [ObservableProperty]
        public partial string BonusPercent { get; set; }

        [ObservableProperty]
        public partial string StatusText { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasIssue))]
        public partial string Issue { get; set; }

        public bool HasIssue => !string.IsNullOrEmpty(Issue);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasLoadError))]
        public partial string LoadError { get; set; }

        public bool HasLoadError => !string.IsNullOrEmpty(LoadError);

        private sealed record Draft(string SlipId, string Stake, string TotalOdds, string Payout, string BonusPercent);

        private static readonly TimeSpan PreviewDelay = TimeSpan.FromMilliseconds(250);

        private readonly IServiceScopeFactory _scopes;
        private readonly DialogService _dialogs;
        private readonly List<ReviewItem> _items = [];
        private readonly Dictionary<int, Draft> _drafts = [];
        private CancellationTokenSource? _previewCts;
        private ReviewPreview? _preview;
        private int _index;
        private int _changes;
        private bool _isOpening;
        private bool _isLoadingDraft;

        public ReviewViewModel(IServiceScopeFactory scopes, DialogService dialogs)
        {
            _scopes = scopes;
            _dialogs = dialogs;

            PositionText = "";
            FileName = "";
            SlipId = Stake = TotalOdds = Payout = BonusPercent = "";
            StatusText = "–";
            Issue = "";
            LoadError = "";

            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(ReviewRequestedMessage message) => _ = OpenAsync();

        partial void OnIsOpenChanged(bool value) => RefreshCommands();

        partial void OnIsBusyChanged(bool value) => RefreshCommands();

        partial void OnSlipIdChanged(string value) => OnFieldChanged();

        partial void OnStakeChanged(string value) => OnFieldChanged();

        partial void OnTotalOddsChanged(string value) => OnFieldChanged();

        partial void OnPayoutChanged(string value) => OnFieldChanged();

        partial void OnBonusPercentChanged(string value) => OnFieldChanged();

        private ReviewItem? CurrentItem =>
            _index >= 0 && _index < _items.Count ? _items[_index] : null;

        private async Task OpenAsync()
        {
            if (IsOpen || _isOpening) return;

            _isOpening = true;
            LoadError = "";
            IReadOnlyList<ReviewItem> queue = [];

            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var review = scope.ServiceProvider.GetRequiredService<ReviewService>();
                queue = await review.GetQueueAsync();
            }
            catch (Exception ex)
            {
                LoadError = $"Couldn't read the review queue: {ex.Message}";
            }
            finally
            {
                _isOpening = false;
            }

            if (queue.Count == 0 && !HasLoadError)
            {
                WeakReferenceMessenger.Default.Send(new ReviewClosedMessage(true));
                return;
            }

            _items.Clear();
            _items.AddRange(queue);
            _drafts.Clear();
            _index = 0;
            _changes = 0;

            ShowCurrent();
            IsOpen = true;
        }

        [RelayCommand(CanExecute = nameof(CanClose))]
        private void Close()
        {
            _previewCts?.Cancel();

            var anyChanges = _changes > 0;

            IsOpen = false;
            _items.Clear();
            _drafts.Clear();
            _index = 0;
            _changes = 0;
            _preview = null;

            ClearDisplay();

            WeakReferenceMessenger.Default.Send(new ReviewClosedMessage(anyChanges));
        }

        private bool CanClose() => IsOpen && !IsBusy;

        [RelayCommand(CanExecute = nameof(CanGoPrevious))]
        private void Previous() => MoveTo(_index - 1);

        private bool CanGoPrevious() => IsOpen && !IsBusy && _index > 0;

        [RelayCommand(CanExecute = nameof(CanGoNext))]
        private void Next() => MoveTo(_index + 1);

        private bool CanGoNext() => IsOpen && !IsBusy && _index < _items.Count - 1;

        [RelayCommand(CanExecute = nameof(CanAcceptCurrent))]
        private async Task AcceptAsync()
        {
            if (CurrentItem is not { } item || !TryBuildEdit(out var edit, out _)) return;

            IsBusy = true;

            try
            {
                ReviewResult result;
                await using (var scope = _scopes.CreateAsyncScope())
                {
                    var review = scope.ServiceProvider.GetRequiredService<ReviewService>();
                    result = await review.AcceptAsync(item.Id, edit);
                }

                switch (result.Outcome)
                {
                    case ReviewOutcome.Saved:
                    case ReviewOutcome.NotFound:
                        _changes++;
                        RemoveCurrent();
                        break;
                    case ReviewOutcome.Duplicate:
                        Issue = "This slip reference is already saved.";
                        break;
                    default:
                        Issue = "Couldn't save it. Check the values.";
                        break;
                }
            }
            catch (Exception ex)
            {
                Issue = $"Couldn't save the slip: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool CanAcceptCurrent() => IsOpen && !IsBusy && _preview?.CanAccept == true;

        [RelayCommand(CanExecute = nameof(CanDiscard))]
        private async Task DiscardAsync()
        {
            if (CurrentItem is not { } item) return;

            try
            {
                var confirmed = await _dialogs.ConfirmAsync(
                    "Discard this slip?",
                    $"{FileName} will be removed from the review queue. The screenshot file is not deleted.",
                    "Discard");

                if (!confirmed) return;

                IsBusy = true;

                await using (var scope = _scopes.CreateAsyncScope())
                {
                    var review = scope.ServiceProvider.GetRequiredService<ReviewService>();
                    await review.DiscardAsync(item.Id);
                }

                _changes++;
                RemoveCurrent();
            }
            catch (Exception ex)
            {
                Issue = $"Couldn't discard the slip: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool CanDiscard() => IsOpen && !IsBusy && HasItems;

        private void MoveTo(int index)
        {
            if (index < 0 || index >= _items.Count) return;

            SaveDraft();
            _index = index;
            ShowCurrent();
        }

        private void RemoveCurrent()
        {
            if (CurrentItem is not { } item) return;

            _items.RemoveAt(_index);
            _drafts.Remove(item.Id);

            if (_index >= _items.Count)
                _index = _items.Count - 1;

            if (_items.Count == 0)
            {
                Close();
                return;
            }

            ShowCurrent();
        }

        private void ShowCurrent()
        {
            HasItems = _items.Count > 0;

            if (CurrentItem is not { } item)
            {
                ClearDisplay();
                RefreshCommands();
                return;
            }

            FileName = Path.GetFileName(item.FilePath);
            PositionText = $"{_index + 1} of {_items.Count}";

            HasImage = File.Exists(item.FilePath);
            IsImageMissing = !HasImage;
            ImageUri = HasImage ? new Uri(item.FilePath) : null;

            LoadDraft(item);
            RefreshCommands();
            SchedulePreview(TimeSpan.Zero);
        }

        private void ClearDisplay()
        {
            HasItems = false;
            PositionText = "";
            FileName = "";
            ImageUri = null;
            HasImage = false;
            IsImageMissing = false;
            StatusText = "–";
            Issue = "";

            _isLoadingDraft = true;
            try
            {
                SlipId = Stake = TotalOdds = Payout = BonusPercent = "";
            }
            finally
            {
                _isLoadingDraft = false;
            }
        }

        private void SaveDraft()
        {
            if (CurrentItem is not { } item) return;

            _drafts[item.Id] = new Draft(SlipId, Stake, TotalOdds, Payout, BonusPercent);
        }

        private void LoadDraft(ReviewItem item)
        {
            var x = item.Extracted;
            var draft = _drafts.TryGetValue(item.Id, out var saved)
                ? saved
                : new Draft(x.SlipId, Format(x.Stake), Format(x.TotalOdds), Format(x.Payout), Format(x.BonusPercent));

            _isLoadingDraft = true;
            try
            {
                SlipId = draft.SlipId;
                Stake = draft.Stake;
                TotalOdds = draft.TotalOdds;
                Payout = draft.Payout;
                BonusPercent = draft.BonusPercent;
            }
            finally
            {
                _isLoadingDraft = false;
            }
        }

        private void OnFieldChanged()
        {
            if (_isLoadingDraft) return;

            _preview = null;
            AcceptCommand.NotifyCanExecuteChanged();
            SchedulePreview(PreviewDelay);
        }

        private void SchedulePreview(TimeSpan delay)
        {
            _previewCts?.Cancel();
            _previewCts = new CancellationTokenSource();

            _ = PreviewAsync(delay, _previewCts.Token);
        }

        private async Task PreviewAsync(TimeSpan delay, CancellationToken ct)
        {
            try
            {
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, ct);

                if (!TryBuildEdit(out var edit, out var parseError))
                {
                    ApplyPreview(null, parseError);
                    return;
                }

                ReviewPreview preview;
                await using (var scope = _scopes.CreateAsyncScope())
                {
                    var review = scope.ServiceProvider.GetRequiredService<ReviewService>();
                    preview = await review.PreviewAsync(edit, ct);
                }

                ct.ThrowIfCancellationRequested();
                ApplyPreview(preview, null);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested)
                    ApplyPreview(null, $"Couldn't check the slip: {ex.Message}");
            }
        }

        private void ApplyPreview(ReviewPreview? preview, string? error)
        {
            _preview = preview;

            StatusText = preview is null
                ? "–"
                : preview.Slip.Status switch
                {
                    SlipStatus.Won => "Won",
                    SlipStatus.Lost => "Lost",
                    SlipStatus.CashedOut => "Cashed out",
                    _ => "Undetermined"
                };

            Issue = error ?? Describe(preview);
            AcceptCommand.NotifyCanExecuteChanged();
        }

        private static string Describe(ReviewPreview? preview)
        {
            if (preview is null) return "";
            if (preview.IsDuplicate) return "This slip reference is already saved.";
            if (preview.Slip.SlipId.Length == 0) return "The slip reference is empty.";
            if (preview.Slip.Status is null) return "The status can't be determined from these numbers.";
            return "";
        }

        private bool TryBuildEdit(out ReviewEdit edit, out string error)
        {
            var invalid = new List<string>();

            var stake = ParseNumber(Stake, "stake", invalid);
            var odds = ParseNumber(TotalOdds, "total odds", invalid);
            var payout = ParseNumber(Payout, "payout", invalid);
            var bonus = ParseNumber(BonusPercent, "bonus %", invalid);

            edit = new ReviewEdit(SlipId.Trim(), stake, odds, payout, bonus);
            error = invalid.Count == 0
                ? ""
                : $"Not a valid number: {string.Join(", ", invalid)}. Use for example 2.50, or leave it empty for none.";

            return invalid.Count == 0;
        }

        private static decimal? ParseNumber(string text, string label, List<string> invalid)
        {
            var trimmed = text.Trim();
            if (trimmed.Length == 0) return null;

            if (decimal.TryParse(trimmed.Replace(',', '.'), NumberStyles.Number,
                    CultureInfo.InvariantCulture, out var value) && value >= 0)
                return value;

            invalid.Add(label);
            return null;
        }

        private static string Format(decimal? value) =>
            value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private void RefreshCommands()
        {
            CloseCommand.NotifyCanExecuteChanged();
            PreviousCommand.NotifyCanExecuteChanged();
            NextCommand.NotifyCanExecuteChanged();
            AcceptCommand.NotifyCanExecuteChanged();
            DiscardCommand.NotifyCanExecuteChanged();
        }
    }
}
