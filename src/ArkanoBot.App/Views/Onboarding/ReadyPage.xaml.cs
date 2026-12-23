using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class ReadyPage : Page
{
    private bool _collectFailed;
    private bool _leaving;

    public ReadyPage()
    {
        InitializeComponent();
    }

    private async void Art_ImageOpened(object sender, RoutedEventArgs e) => await Fade.InAsync(Art);

    private async void Back_Click(object sender, RoutedEventArgs e)
    {
        if (await LeaveAsync())
        {
            App.MainWindow?.NavigateRoot(typeof(FeaturesPage), slideFromRight: false);
        }
    }

    /// <summary>Oculta la página con un fundido. Devuelve false si ya se estaba saliendo.</summary>
    private async Task<bool> LeaveAsync()
    {
        if (_leaving)
        {
            return false;
        }
        _leaving = true;
        await Fade.OutAsync(Art, TextPanel);
        return true;
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_collectFailed)
        {
            await FinishAsync();   // Segundo clic tras un fallo: continuar igualmente.
            return;
        }

        StartButton.IsEnabled = false;
        CollectingPanel.Visibility = Visibility.Visible;
        ErrorBar.IsOpen = false;
        try
        {
            await SystemInfoService.GetAsync(forceRefresh: true);
            await FinishAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("Fallo al recopilar los datos del equipo", ex);
            _collectFailed = true;
            CollectingPanel.Visibility = Visibility.Collapsed;
            StartButton.IsEnabled = true;
            StartButton.Content = L.T("Continuar");
            ErrorBar.IsOpen = true;
        }
    }

    private async Task FinishAsync()
    {
        if (!await LeaveAsync())
        {
            return;
        }
        AppSettings.Current.OnboardingCompleted = true;
        AppSettings.Current.Save();
        App.MainWindow?.NavigateRoot(typeof(ShellPage));
    }
}
