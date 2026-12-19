using System.Collections.ObjectModel;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class SoftwarePage : Page
{
    private const string CatalogScript = """
        $installed = Get-ArkanoInstalledPrograms
        foreach ($s in Get-ArkanoSoftwareCatalog) {
            $reason = Test-ArkanoSoftwareCompatibility -Item $s
            [pscustomobject]@{
                Id          = $s.id
                Name        = $s.name
                Category    = [string]$s.category
                Notes       = [string](Get-ArkanoProperty $s 'notes')
                Installed   = Test-ArkanoSoftwareInstalled -Item $s -InstalledPrograms $installed
                Compatible  = -not $reason
                Reason      = [string]$reason
                Recommended = @(Get-ArkanoProperty $s 'recommendedTiers') -contains 'VIP'
            }
        }
        """;

    private readonly ObservableCollection<SoftwareItem> _items = [];
    private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
    private bool _installing;

    public SoftwarePage()
    {
        InitializeComponent();
        SoftwareList.ItemsSource = _items;
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (_items.Count > 0)
        {
            return;
        }
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Invoke-Expression",
                new Dictionary<string, object> { ["Command"] = CatalogScript });
            foreach (var o in output)
            {
                string S(string n) => o.Properties[n]?.Value?.ToString() ?? string.Empty;
                _items.Add(new SoftwareItem
                {
                    Id = S("Id"),
                    Name = S("Name"),
                    Category = S("Category"),
                    Notes = S("Notes"),
                    Installed = o.Properties["Installed"]?.Value is true,
                    Compatible = o.Properties["Compatible"]?.Value is true,
                    IncompatibleReason = S("Reason"),
                    RecommendedForPlus = o.Properties["Recommended"]?.Value is true,
                });
            }
        }
        catch (Exception ex)
        {
            ShowResult(false, "No pude cargar el catálogo de programas", ex.Message);
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SoftwareItem item } || _installing)
        {
            return;
        }

        if (item.RecommendedForPlus && !await ConfirmAsync(
                $"¿Instalar {item.Name}?",
                "Esta opción está recomendada sólo para ArkanoidOS + (Plus) y VIP. En otras ediciones puede consumir más recursos de los esperados."))
        {
            return;
        }

        _installing = true;
        item.IsBusy = true;
        ResultBar.IsOpen = false;
        ProgressTitle.Text = $"Instalando {item.Name}...";
        ProgressDetail.Text = "Preparando la descarga";
        ProgressCard.Visibility = Visibility.Visible;
        ArkanoBotService.Instance.MessageReceived += OnBotMessage;
        try
        {
            var result = await ArkanoBotService.Instance.InvokeActionAsync("Install-ArkanoSoftware",
                new Dictionary<string, object> { ["Id"] = item.Id });
            if (result.Success)
            {
                item.Installed = true;
            }
            ShowResult(result.Success, result.Success ? $"{item.Name}" : $"No se pudo instalar {item.Name}", result.Message);
            if (result.ManualUrl is { } url)
            {
                await Windows.System.Launcher.LaunchUriAsync(new Uri(url));
            }
        }
        finally
        {
            ArkanoBotService.Instance.MessageReceived -= OnBotMessage;
            ProgressCard.Visibility = Visibility.Collapsed;
            item.IsBusy = false;
            _installing = false;
        }
    }

    // Mensajes del bot (fases de descarga/instalación) mostrados en vivo.
    private void OnBotMessage(object? sender, string message) =>
        _dispatcher.TryEnqueue(() => ProgressDetail.Text = message.Trim());

    private void ShowResult(bool success, string title, string message)
    {
        ResultBar.Severity = success ? InfoBarSeverity.Success : InfoBarSeverity.Error;
        ResultBar.Title = title;
        ResultBar.Message = message;
        ResultBar.IsOpen = true;
    }

    private async Task<bool> ConfirmAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = title,
            Content = message,
            PrimaryButtonText = "Instalar de todos modos",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
