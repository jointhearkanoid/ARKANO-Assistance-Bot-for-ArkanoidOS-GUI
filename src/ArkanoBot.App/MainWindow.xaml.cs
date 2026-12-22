using System.Runtime.InteropServices;
using ArkanoBot.Services;
using ArkanoBot.Views;
using ArkanoBot.Views.Onboarding;
using ArkanoBot.Views.Pages;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using Windows.UI;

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
        if (Content is FrameworkElement root)
        {
            root.ActualThemeChanged += (_, _) => UpdateCaptionButtons();
        }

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
            UpdateCaptionButtons();
        }
    }

    // Los botones de minimizar, maximizar y cerrar los dibuja Windows y no siguen el tema de la app:
    // sin esto, sus iconos quedan negros sobre el fondo oscuro.
    private void UpdateCaptionButtons()
    {
        var dark = (Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark;
        var foreground = dark ? Colors.White : Colors.Black;
        var overlay = dark ? (byte)0xFF : (byte)0x00;
        var bar = AppWindow.TitleBar;
        bar.ButtonForegroundColor = foreground;
        bar.ButtonHoverForegroundColor = foreground;
        bar.ButtonPressedForegroundColor = foreground;
        bar.ButtonInactiveForegroundColor = dark ? Color.FromArgb(0xFF, 0x9A, 0x9A, 0x9A) : Color.FromArgb(0xFF, 0x7A, 0x7A, 0x7A);
        bar.ButtonBackgroundColor = Colors.Transparent;
        bar.ButtonInactiveBackgroundColor = Colors.Transparent;
        bar.ButtonHoverBackgroundColor = Color.FromArgb(0x18, overlay, overlay, overlay);
        bar.ButtonPressedBackgroundColor = Color.FromArgb(0x10, overlay, overlay, overlay);
    }

    /// <summary>Aplica el idioma y vuelve a crear la pantalla principal para que todos los textos cambien.</summary>
    public void ApplyLanguage(string language)
    {
        App.SetLanguage(language);
        OptimizationPage.ResetCatalog();
        RootFrame.Navigate(typeof(ShellPage), "Settings", new SuppressNavigationTransitionInfo());
        RootFrame.BackStack.Clear();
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
