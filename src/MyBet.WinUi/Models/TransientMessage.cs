using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MyBet.WinUi.ViewModels
{
    public partial class TransientMessage : ObservableObject
    {
        [ObservableProperty]
        public partial string Text { get; set; }

        [ObservableProperty]
        public partial bool IsShown { get; set; }

        public static readonly TimeSpan DefaultHideAfter = TimeSpan.FromSeconds(4);

        public TimeSpan HideAfter { get; set; }
        private CancellationTokenSource? _cts;

        public TransientMessage(TimeSpan? hideAfter = null)
        {
            Text = "";
            HideAfter = hideAfter ?? DefaultHideAfter;
        }

        public void Show(string text, bool sticky = false, TimeSpan? hideAfter = null)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            Text = text;
            IsShown = true;

            if (!sticky)
                _ = HideLaterAsync(hideAfter ?? HideAfter, _cts.Token);
        }

        public void Clear()
        {
            _cts?.Cancel();
            IsShown = false;
        }

        private async Task HideLaterAsync(TimeSpan delay, CancellationToken token)
        {
            try
            {
                await Task.Delay(delay, token);
                IsShown = false;
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}