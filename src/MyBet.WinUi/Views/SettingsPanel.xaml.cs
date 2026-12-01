using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class SettingsPanel : UserControl
    {
        public SettingsViewModel ViewModel { get; }

        public static double ToOpacity(bool visible) => visible ? 1 : 0;

        public SettingsPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<SettingsViewModel>();
            InitializeComponent();

            Loaded += async (_, _) => await ViewModel.LoadModelsCommand.ExecuteAsync(null);
        }
    }
}