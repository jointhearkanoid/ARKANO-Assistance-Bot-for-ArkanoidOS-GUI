using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace ArkanoBot.Views.Onboarding;

/// <summary>Fundidos del asistente de inicio. Si Windows tiene las animaciones desactivadas, el cambio es inmediato.</summary>
internal static class Fade
{
    private static readonly TimeSpan InDuration = TimeSpan.FromMilliseconds(900);
    private static readonly TimeSpan OutDuration = TimeSpan.FromMilliseconds(500);
    private static readonly UISettings Settings = new();

    public static Task InAsync(params UIElement[] elements) => RunAsync(1, InDuration, elements);

    public static Task OutAsync(params UIElement[] elements) => RunAsync(0, OutDuration, elements);

    private static Task RunAsync(double opacity, TimeSpan duration, UIElement[] elements)
    {
        if (!Settings.AnimationsEnabled)
        {
            foreach (var element in elements)
            {
                element.Opacity = opacity;
            }
            return Task.CompletedTask;
        }

        var storyboard = new Storyboard();
        foreach (var element in elements)
        {
            // Sin From: parte de la opacidad actual, así un cambio rápido no da saltos.
            var animation = new DoubleAnimation
            {
                To = opacity,
                Duration = duration,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Storyboard.SetTarget(animation, element);
            Storyboard.SetTargetProperty(animation, "Opacity");
            storyboard.Children.Add(animation);
        }
        var done = new TaskCompletionSource();
        storyboard.Completed += (_, _) => done.TrySetResult();
        storyboard.Begin();
        return done.Task;
    }
}
