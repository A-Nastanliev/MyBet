using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MyBet.Application.Stats;
using MyBet.Domain.Enums;
using MyBet.WinUi.Messages;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class StatsViewModel : ObservableObject, IRecipient<HomeFolderChangedMessage>
    {
        private static readonly SlipStatus[] AllStatuses = Enum.GetValues<SlipStatus>();

        [ObservableProperty]
        public partial bool ShowWon { get; set; }

        [ObservableProperty]
        public partial bool ShowLost { get; set; }

        [ObservableProperty]
        public partial bool ShowCashedOut { get; set; }

        [ObservableProperty]
        public partial bool ShowStaked { get; set; }

        [ObservableProperty]
        public partial bool ShowReturned { get; set; }

        [ObservableProperty]
        public partial bool ShowProfit { get; set; }

        [ObservableProperty]
        public partial bool ShowRoi { get; set; }

        [ObservableProperty]
        public partial string Staked { get; set; }

        [ObservableProperty]
        public partial string Returned { get; set; }

        [ObservableProperty]
        public partial string Profit { get; set; }

        [ObservableProperty]
        public partial string Roi { get; set; }

        [ObservableProperty]
        public partial int ReviewCount { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
        public partial string ErrorMessage { get; set; }

        public bool HasErrorMessage => !string.IsNullOrEmpty(ErrorMessage);

        private readonly IServiceScopeFactory _scopes;
        private readonly bool _isReady;
        private int _version;

        public StatsViewModel(IServiceScopeFactory scopes)
        {
            _scopes = scopes;

            ShowWon = ShowLost = ShowCashedOut = true;
            ShowStaked = ShowReturned = ShowProfit = ShowRoi = true;
            Staked = Returned = Profit = Roi = "–";
            ErrorMessage = "";

            _isReady = true;

            WeakReferenceMessenger.Default.Register(this);
        }

        public void Receive(HomeFolderChangedMessage message) => _ = RefreshAsync();

        partial void OnShowWonChanged(bool value) => OnSlipFilterChanged();

        partial void OnShowLostChanged(bool value) => OnSlipFilterChanged();

        partial void OnShowCashedOutChanged(bool value) => OnSlipFilterChanged();

        [RelayCommand]
        private async Task RefreshAsync()
        {
            var version = ++_version;

            try
            {
                var statuses = SelectedStatuses();

                await using var scope = _scopes.CreateAsyncScope();
                var stats = scope.ServiceProvider.GetRequiredService<StatsService>();

                var result = await stats.GetAsync(statuses.Count == 0 ? AllStatuses : statuses);
                if (statuses.Count == 0)
                    result = new StatsResult(0, 0, 0, 0, 0, 0, result.ReviewQueueCount);

                if (version != _version) return;

                Show(result);
                ErrorMessage = "";
            }
            catch (Exception ex)
            {
                if (version == _version)
                    ErrorMessage = $"Couldn't read the statistics: {ex.Message}";
            }
        }

        private void OnSlipFilterChanged()
        {
            if (_isReady) _ = RefreshAsync();
        }

        private List<SlipStatus> SelectedStatuses()
        {
            var statuses = new List<SlipStatus>();
            if (ShowWon) statuses.Add(SlipStatus.Won);
            if (ShowLost) statuses.Add(SlipStatus.Lost);
            if (ShowCashedOut) statuses.Add(SlipStatus.CashedOut);
            return statuses;
        }

        private void Show(StatsResult result)
        {
            var culture = CultureInfo.CurrentCulture;

            Staked = result.Staked.ToString("N2", culture);
            Returned = result.Returned.ToString("N2", culture);
            Profit = result.Profit.ToString("+#,##0.00;-#,##0.00;0.00", culture);
            Roi = result.Roi is { } roi ? roi.ToString("+0.0%;-0.0%;0.0%", culture) : "n/a";
            ReviewCount = result.ReviewQueueCount;
        }
    }
}