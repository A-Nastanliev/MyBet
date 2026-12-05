using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class GalleryPanel : UserControl
    {
        public GalleryViewModel ViewModel { get; }

        public GalleryPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<GalleryViewModel>();
            InitializeComponent();

            Loaded += async (_, _) => await ViewModel.LoadCommand.ExecuteAsync(null);
        }

        public static Visibility BoolToVisibility(bool value) =>
            value ? Visibility.Visible : Visibility.Collapsed;
    }
}