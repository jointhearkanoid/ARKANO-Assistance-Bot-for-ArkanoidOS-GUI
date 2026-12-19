using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class SplashPage : Page
{
    public SplashPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await PrepareAsync();
    }

    private async Task PrepareAsync()
    {
        ErrorBar.IsOpen = false;
        Ring.IsActive = true;
        try
        {
            // Se muestra al menos un instante para que la transición no sea brusca.
            await Task.WhenAll(ArkanoBotService.Instance.InitializeAsync(), Task.Delay(1500));
            App.MainWindow?.NavigateRoot(typeof(WelcomePage));
        }
        catch (Exception ex)
        {
            Ring.IsActive = false;
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
    }

    private async void Retry_Click(object sender, RoutedEventArgs e) => await PrepareAsync();
}
