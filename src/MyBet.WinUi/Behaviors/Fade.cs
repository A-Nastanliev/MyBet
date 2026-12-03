using Microsoft.UI.Xaml;
using System;

namespace MyBet.WinUi.Behaviors
{
    public static class Fade
    {
        private const double DefaultDurationMs = 400;

        public static readonly DependencyProperty DurationMsProperty =
            DependencyProperty.RegisterAttached(
                "DurationMs", typeof(double), typeof(Fade),
                new PropertyMetadata(DefaultDurationMs, OnDurationChanged));

        public static double GetDurationMs(UIElement element) => (double)element.GetValue(DurationMsProperty);

        public static void SetDurationMs(UIElement element, double value) => element.SetValue(DurationMsProperty, value);

        private static void OnDurationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is UIElement { OpacityTransition: { } transition })
                transition.Duration = TimeSpan.FromMilliseconds((double)e.NewValue);
        }

        public static readonly DependencyProperty IsShownProperty =
            DependencyProperty.RegisterAttached(
                "IsShown", typeof(bool), typeof(Fade), new PropertyMetadata(true, OnIsShownChanged));

        public static bool GetIsShown(UIElement element) => (bool)element.GetValue(IsShownProperty);

        public static void SetIsShown(UIElement element, bool value) => element.SetValue(IsShownProperty, value);

        private static void OnIsShownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not UIElement element) return;

            var shown = (bool)e.NewValue;

            element.Opacity = shown ? 1 : 0;
            element.OpacityTransition ??= new ScalarTransition
            {
                Duration = TimeSpan.FromMilliseconds(GetDurationMs(element))
            };
        }
    }
}