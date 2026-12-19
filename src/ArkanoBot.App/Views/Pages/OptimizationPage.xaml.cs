using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class OptimizationPage : Page
{
    private const string CatalogScript = """
        $si = (Get-ArkanoContext).SystemInfo
        foreach ($t in Get-ArkanoTweakCatalog) {
            $reason = Test-ArkanoTweakCompatibility -Tweak $t
            [pscustomobject]@{
                Id          = $t.id
                Name        = $t.name
                Risk        = [string]$t.risk
                Description = (@($t.description) -join ' ')
                Compatible  = -not $reason
                Reason      = [string]$reason
                WarnTier    = (@(Get-ArkanoProperty $t 'warnTiers') -contains $si.ArkanoidTier)
                Tier        = [string]$si.ArkanoidTier
            }
        }
        """;

    private bool _loaded;

    public OptimizationPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (_loaded)
        {
            return;
        }
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(CatalogScript);
            TweakList.ItemsSource = output.Select(TweakItem.FromPSObject).ToList();
            _loaded = true;
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void Tweak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TweakItem tweak })
        {
            ShellPage.Current?.Navigate(typeof(TweakPage), tweak);
        }
    }

    private void Backups_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(BackupsPage));

    private void Startup_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(StartupAppsPage));

    private void Bloat_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(BloatAppsPage));
}
