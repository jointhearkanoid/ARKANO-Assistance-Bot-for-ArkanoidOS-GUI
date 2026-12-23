using System.Windows;
using System.Windows.Media.Animation;

namespace ArkanoBot.Views.Onboarding;

/// <summary>Fundidos del asistente de inicio, con los mismos tiempos que la versión WinUI. Si Windows tiene
/// las animaciones desactivadas, el cambio es inmediato.</summary>
internal static class Fade
{
    private static readonly TimeSpan InDuration = TimeSpan.FromMilliseconds(900);
    private static readonly TimeSpan OutDuration = TimeSpan.FromMilliseconds(500);

    public static Task InAsync(UIElement element) => RunAsync(element, 1, InDuration);

    public static Task OutAsync(UIElement element) => RunAsync(element, 0, OutDuration);

    /// <summary>Fija la opacidad sin animación.</summary>
    public static void Set(UIElement element, double opacity)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.Opacity = opacity;
    }

    private static Task RunAsync(UIElement element, double opacity, TimeSpan duration)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            Set(element, opacity);
            return Task.CompletedTask;
        }

        // Sin From: parte de la opacidad actual, así un cambio rápido no da saltos.
        var animation = new DoubleAnimation
        {
            To = opacity,
            Duration = duration,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        var done = new TaskCompletionSource<bool>();
        animation.Completed += (_, _) => done.TrySetResult(true);
        element.BeginAnimation(UIElement.OpacityProperty, animation);
        return done.Task;
    }
}
