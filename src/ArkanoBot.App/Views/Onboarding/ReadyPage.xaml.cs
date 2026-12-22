using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class ReadyPage : Page
{
    private bool _collectFailed;

    public ReadyPage()
    {
        InitializeComponent();
    }

    private void Back_Click(object sender, RoutedEventArgs e) =>
        App.MainWindow?.NavigateRoot(typeof(FeaturesPage), slideFromRight: false);

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_collectFailed)
        {
            Finish();   // Segundo clic tras un fallo: continuar igualmente.
            return;
        }

        StartButton.IsEnabled = false;
        CollectingPanel.Visibility = Visibility.Visible;
        ErrorBar.IsOpen = false;
        try
        {
            await SystemInfoService.GetAsync(forceRefresh: true);
            Finish();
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

    private static void Finish()
    {
        AppSettings.Current.OnboardingCompleted = true;
        AppSettings.Current.Save();
        App.MainWindow?.NavigateRoot(typeof(ShellPage));
    }
}
