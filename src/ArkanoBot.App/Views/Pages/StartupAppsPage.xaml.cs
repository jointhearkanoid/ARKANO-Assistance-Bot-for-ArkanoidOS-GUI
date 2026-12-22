using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class StartupAppsPage : Page
{
    public StartupAppsPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoStartupEntries");
            var items = output.Select(o => new StartupItem
            {
                Source = o,
                Name = o.Str("Name"),
                Command = o.Str("Command"),
                Scope = L.Bot(o.Str("Scope")),
                Enabled = o.Bool("Enabled"),
            }).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            StartupList.ItemsSource = items;
            EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude leer los programas de inicio"), ex.Message);
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private async void Toggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleSwitch { Tag: StartupItem item } toggle || toggle.IsOn == item.Enabled)
        {
            return;
        }
        var enable = toggle.IsOn;
        toggle.IsEnabled = false;
        try
        {
            await ArkanoBotService.Instance.InvokeAsync("Set-ArkanoStartupEntryState",
                new Dictionary<string, object> { ["Entry"] = item.Source, ["Enabled"] = enable });
            item.Enabled = enable;
            Operation.Show(InfoBarSeverity.Success, enable ? L.F("{0} se iniciará con Windows", item.Name) : L.F("{0} ya no se iniciará con Windows", item.Name),
                L.T("El cambio se aplicará en el próximo inicio de sesión."));
        }
        catch (Exception ex)
        {
            toggle.IsOn = item.Enabled;
            Operation.Show(InfoBarSeverity.Error, L.F("No pude cambiar {0}", item.Name), ex.Message);
        }
        finally
        {
            toggle.IsEnabled = true;
        }
    }
}
