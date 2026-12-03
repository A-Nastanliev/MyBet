using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class HomeFolderPanel : UserControl
    {
        public HomeFolderViewModel ViewModel { get; }

        public HomeFolderPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<HomeFolderViewModel>();
            InitializeComponent();

            Loaded += async (_, _) => await ViewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}