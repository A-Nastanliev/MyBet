using Microsoft.UI.Xaml;
using Microsoft.Xaml.Interactivity;
using System;

namespace MyBet.WinUi.Behaviors
{
    public sealed class FadeBehavior : Behavior<UIElement>
    {
        public static readonly DependencyProperty IsShownProperty =
            DependencyProperty.Register(
                nameof(IsShown), typeof(bool), typeof(FadeBehavior),
                new PropertyMetadata(true, OnIsShownChanged));

        public static readonly DependencyProperty DurationMsProperty =
            DependencyProperty.Register(
                nameof(DurationMs), typeof(double), typeof(FadeBehavior),
                new PropertyMetadata(400d, OnDurationMsChanged));

        public bool IsShown
        {
            get => (bool)GetValue(IsShownProperty);
            set => SetValue(IsShownProperty, value);
        }

        public double DurationMs
        {
            get => (double)GetValue(DurationMsProperty);
            set => SetValue(DurationMsProperty, value);
        }

        protected override void OnAttached()
        {
            base.OnAttached();

            AssociatedObject.Opacity = IsShown ? 1 : 0;
            AssociatedObject.OpacityTransition = new ScalarTransition
            {
                Duration = TimeSpan.FromMilliseconds(DurationMs)
            };
        }

        protected override void OnDetaching()
        {
            AssociatedObject.OpacityTransition = null;
            base.OnDetaching();
        }

        private static void OnIsShownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FadeBehavior { AssociatedObject: { } element } behavior)
                element.Opacity = behavior.IsShown ? 1 : 0;
        }

        private static void OnDurationMsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FadeBehavior { AssociatedObject.OpacityTransition: { } transition } behavior)
                transition.Duration = TimeSpan.FromMilliseconds(behavior.DurationMs);
        }
    }
}