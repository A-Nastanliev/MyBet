using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class StatsPanel : UserControl
    {
        public StatsViewModel ViewModel { get; }

        public StatsPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<StatsViewModel>();
            InitializeComponent();

            Loaded += async (_, _) => await ViewModel.RefreshCommand.ExecuteAsync(null);
        }
    }
}