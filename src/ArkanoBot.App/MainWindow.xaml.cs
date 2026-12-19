using System.Runtime.InteropServices;
using ArkanoBot.Services;
using ArkanoBot.Views;
using ArkanoBot.Views.Onboarding;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;

namespace ArkanoBot;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Fondo: Mica en Windows 11; Acrylic en Windows 10 (Mica no existe allí).
        SystemBackdrop = MicaController.IsSupported() ? new MicaBackdrop() : new DesktopAcrylicBackdrop();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "ArkanoBot.ico"));
        AppTitleText.Text = $"ARKANO Assistance Bot for ArkanoidOS, v{AppInfo.ShortVersion}";

        ResizeAndCenter(1280, 820);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = ScaleToPixels(960);
            presenter.PreferredMinimumHeight = ScaleToPixels(640);
        }

        ApplyTheme(AppSettings.Current.Theme);

        // Primer inicio: asistente de bienvenida. Después: directo a la pantalla principal.
        if (AppSettings.Current.OnboardingCompleted)
        {
            _ = ArkanoBotService.Instance.InitializeAsync();   // Prepara el motor en segundo plano
            RootFrame.Navigate(typeof(ShellPage));
        }
        else
        {
            RootFrame.Navigate(typeof(SplashPage));
        }
    }

    /// <summary>Navega en el marco raíz (asistente de bienvenida ↔ pantalla principal).</summary>
    public void NavigateRoot(Type page, object? parameter = null, bool slideFromRight = true)
    {
        var effect = slideFromRight ? SlideNavigationTransitionEffect.FromRight : SlideNavigationTransitionEffect.FromLeft;
        RootFrame.Navigate(page, parameter, new SlideNavigationTransitionInfo { Effect = effect });
    }

    public void ApplyTheme(string theme)
    {
        if (Content is FrameworkElement root)
        {
            root.RequestedTheme = theme switch
            {
                "Light" => ElementTheme.Light,
                "Dark" => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
        }
    }

    private void ResizeAndCenter(int width, int height)
    {
        var w = ScaleToPixels(width);
        var h = ScaleToPixels(height);
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        w = Math.Min(w, area.Width);
        h = Math.Min(h, area.Height);
        AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h));
    }

    private int ScaleToPixels(int value)
    {
        var dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        return (int)(value * (dpi == 0 ? 96 : dpi) / 96.0);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
