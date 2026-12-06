using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;

namespace MyBet.WinUi.Views
{
    public sealed partial class ModelPanel : UserControl
    {
        public ModelViewModel ViewModel { get; }

        public ModelPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<ModelViewModel>();
            InitializeComponent();

            Loaded += async (_, _) => await ViewModel.LoadModelsCommand.ExecuteAsync(null);
        }
    }
}