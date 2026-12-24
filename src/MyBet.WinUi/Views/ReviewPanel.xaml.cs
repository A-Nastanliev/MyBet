using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MyBet.WinUi.ViewModels;
using System.ComponentModel;

namespace MyBet.WinUi.Views
{
    public sealed partial class ReviewPanel : UserControl
    {
        public ReviewViewModel ViewModel { get; }

        public ReviewPanel()
        {
            ViewModel = App.Host.Services.GetRequiredService<ReviewViewModel>();
            InitializeComponent();

            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ReviewViewModel.IsOpen) or nameof(ReviewViewModel.PositionText)
                && ViewModel.IsOpen && ViewModel.HasItems)
            {
                DispatcherQueue.TryEnqueue(() => SlipIdBox.Focus(FocusState.Programmatic));
            }
        }

        private void SlipImage_ImageOpened(object sender, RoutedEventArgs e)
        {
            SlipScroller.UpdateLayout();
            SlipScroller.ChangeView(null, SlipScroller.ScrollableHeight, null, disableAnimation: true);
        }
    }
}