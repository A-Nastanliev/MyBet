using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class UpdatePanel : UserControl
    {
        public UpdateViewModel ViewModel { get; }

        public UpdatePanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<UpdateViewModel>();
            InitializeComponent();
        }
    }
}
