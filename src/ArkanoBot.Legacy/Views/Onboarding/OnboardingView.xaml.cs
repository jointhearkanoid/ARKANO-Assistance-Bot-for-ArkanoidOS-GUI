using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArkanoBot.Services;
using Wpf.Ui.Appearance;

namespace ArkanoBot.Views.Onboarding;

public partial class OnboardingView : UserControl
{
    private readonly OnboardingSlide[] _slides = OnboardingSlide.All;
    private FrameworkElement? _panel;   // Pantalla visible
    private bool _switching;            // Cambiando de pantalla
    private int _slide;                 // Diapositiva elegida
    private bool _changingSlide;
    private bool _collectFailed;

    /// <summary>El asistente terminó y ya se desvaneció.</summary>
    public event EventHandler? Finished;

    public OnboardingView()
    {
        InitializeComponent();
        LogoImage.Source = LoadImage(IsLight ? "ArkanoLogoLight.png" : "ArkanoLogo.png");
        ReadyArt.Source = LoadImage("Onboarding/Ready.png");
        for (var i = 0; i < _slides.Length; i++)
        {
            Pager.Children.Add(CreatePip(i));
        }
        Loaded += OnLoaded;
    }

    private static bool IsLight => ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Light;

    private static BitmapImage LoadImage(string name) => new(new Uri($"pack://application:,,,/Assets/{name}"));

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        Focus();
        var shown = SwitchToAsync(SplashPanel);
        await PrepareAsync();
        await shown;
    }

    /// <summary>Funde la pantalla actual con la siguiente. No hace nada si ya hay un cambio en curso.</summary>
    private async Task SwitchToAsync(FrameworkElement panel)
    {
        if (_switching)
        {
            return;
        }
        _switching = true;
        if (_panel is not null)
        {
            await Fade.OutAsync(_panel);
            _panel.Visibility = Visibility.Collapsed;
        }
        if (panel == FeaturesPanel)
        {
            _slide = 0;
            RenderSlide();
        }
        _panel = panel;
        Fade.Set(panel, 0);
        panel.Visibility = Visibility.Visible;
        Focus();   // El botón pulsado ya no está a la vista: las flechas del teclado siguen funcionando.
        _switching = false;
        await Fade.InAsync(panel);
    }

    // Preparación del motor

    private async Task PrepareAsync()
    {
        SplashError.Visibility = Visibility.Collapsed;
        SplashRing.Visibility = Visibility.Visible;
        try
        {
            // Se muestra al menos un instante para que la transición no sea brusca.
            await Task.WhenAll(ArkanoBotService.Instance.InitializeAsync(), Task.Delay(1500));
        }
        catch (Exception ex)
        {
            AppLog.Error("El asistente no pudo preparar el motor", ex);
            SplashRing.Visibility = Visibility.Collapsed;
            SplashErrorBar.Message = ex.Message;
            SplashError.Visibility = Visibility.Visible;
            return;
        }
        await SwitchToAsync(WelcomePanel);
    }

    private async void Retry_Click(object sender, RoutedEventArgs e) => await PrepareAsync();

    private async void SkipEngine_Click(object sender, RoutedEventArgs e) => await SwitchToAsync(WelcomePanel);

    private async void Welcome_Click(object sender, RoutedEventArgs e) => await SwitchToAsync(FeaturesPanel);

    // Carrusel

    private void RenderSlide()
    {
        var slide = _slides[_slide];
        SlideArt.Source = LoadImage($"Onboarding/{slide.Art}.png");

        SlideTitle.Inlines.Clear();
        SlideTitle.Inlines.Add(new Run(slide.Title));
        if (slide.Highlight is not null)
        {
            // El verde lima de la marca no se lee sobre el fondo claro, que es el que se usa en Windows 7 y 8.1.
            SlideTitle.Inlines.Add(new Underline(new Run(slide.Highlight))
            {
                Foreground = (Brush)FindResource(IsLight ? "ArkanoVioletBrush" : "ArkanoHighlightBrush"),
            });
        }

        SlideBody.Children.Clear();
        foreach (var paragraph in slide.Body.Split('\n'))
        {
            SlideBody.Children.Add(new TextBlock
            {
                Style = (Style)FindResource("OnboardingBodyStyle"),
                Margin = new Thickness(0, 8, 0, 0),
                Text = paragraph,
            });
        }
        UpdatePager();
    }

    private async void ShowSlide(int index)
    {
        if (index == _slide || _switching || _panel != FeaturesPanel)
        {
            return;
        }
        _slide = index;
        UpdatePager();
        if (_changingSlide)
        {
            return;   // El fundido en curso mostrará la última diapositiva elegida.
        }
        _changingSlide = true;
        await Fade.OutAsync(SlidePanel);
        _changingSlide = false;
        RenderSlide();
        await Fade.InAsync(SlidePanel);
    }

    private async void GoPrevious()
    {
        if (_slide == 0)
        {
            await SwitchToAsync(WelcomePanel);
        }
        else
        {
            ShowSlide(_slide - 1);
        }
    }

    private async void GoNext()
    {
        if (_slide == _slides.Length - 1)
        {
            await SwitchToAsync(ReadyPanel);
        }
        else
        {
            ShowSlide(_slide + 1);
        }
    }

    private void Previous_Click(object sender, RoutedEventArgs e) => GoPrevious();

    private void Next_Click(object sender, RoutedEventArgs e) => GoNext();

    private void View_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_panel != FeaturesPanel || e.Key is not (Key.Left or Key.Right))
        {
            return;
        }
        e.Handled = true;
        if (e.Key == Key.Left)
        {
            GoPrevious();
        }
        else
        {
            GoNext();
        }
    }

    private Button CreatePip(int index)
    {
        var pip = new Button { Style = (Style)FindResource("OnboardingPipStyle") };
        AutomationProperties.SetName(pip, L.F("Página {0}", index + 1));
        pip.Click += (_, _) => ShowSlide(index);
        return pip;
    }

    private void UpdatePager()
    {
        for (var i = 0; i < Pager.Children.Count; i++)
        {
            ((Button)Pager.Children[i]).Tag = i == _slide;   // El estilo agranda el punto activo.
        }
    }

    // Último paso

    private async void Back_Click(object sender, RoutedEventArgs e) => await SwitchToAsync(FeaturesPanel);

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_collectFailed)
        {
            await FinishAsync();   // Segundo clic tras un fallo: continuar igualmente.
            return;
        }

        StartButton.IsEnabled = false;
        CollectingPanel.Visibility = Visibility.Visible;
        ReadyErrorBar.IsOpen = false;
        try
        {
            await SystemInfoService.GetAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("Fallo al recopilar los datos del equipo", ex);
            _collectFailed = true;
            CollectingPanel.Visibility = Visibility.Collapsed;
            StartButton.IsEnabled = true;
            StartButton.Content = L.T("Continuar");
            ReadyErrorBar.IsOpen = true;
            return;
        }
        await FinishAsync();
    }

    private async Task FinishAsync()
    {
        if (_switching)
        {
            return;
        }
        _switching = true;
        OnboardingSetting.Save(completed: true);
        await Fade.OutAsync(this);
        Finished?.Invoke(this, EventArgs.Empty);
    }
}
