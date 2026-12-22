using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public partial class StartupAppsPage : Page, IArkanoPage
{
    public StartupAppsPage()
    {
        InitializeComponent();
        if (OsInfo.Build < 9200)
        {
            IntroText.Text = L.T("Desactiva los programas que no necesitas al encender el equipo. Usa el mismo mecanismo que la Configuración del sistema de Windows 7 (msconfig), así que puedes volver a activarlos aquí o desde msconfig. Los cambios se aplican en el próximo inicio de sesión.");
        }
    }

    public async void OnNavigatedTo(object? parameter) => await LoadAsync();

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private async Task LoadAsync()
    {
        LoadingRing.Visibility = Visibility.Visible;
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
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    // El interruptor no está enlazado en las dos direcciones: sólo cambia si el bot aplicó el cambio.
    private async void Toggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleSwitch { Tag: StartupItem item } toggle || item.Source is null)
        {
            return;
        }
        var enable = toggle.IsChecked == true;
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
            toggle.IsChecked = item.Enabled;
            Operation.Show(InfoBarSeverity.Error, L.F("No pude cambiar {0}", item.Name), ex.Message);
        }
        finally
        {
            toggle.IsEnabled = true;
        }
    }
}
