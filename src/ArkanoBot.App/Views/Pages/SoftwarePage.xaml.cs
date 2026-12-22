using System.Collections.ObjectModel;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class SoftwarePage : Page
{
    // IconPath: el ejecutable del programa instalado (rutas de "detect") o el icono de su desinstalador.
    private const string CatalogScript = """
        $installed = Get-ArkanoInstalledPrograms
        foreach ($s in Get-ArkanoSoftwareCatalog) {
            $reason = Test-ArkanoSoftwareCompatibility -Item $s
            $isInstalled = Test-ArkanoSoftwareInstalled -Item $s -InstalledPrograms $installed
            $icon = ''
            if ($isInstalled) {
                $detect = Get-ArkanoProperty $s 'detect'
                foreach ($p in @(Get-ArkanoProperty $detect 'paths')) {
                    if (-not $p) { continue }
                    $path = Expand-ArkanoPath $p
                    if ($path -notmatch '%' -and (Test-Path -LiteralPath $path)) { $icon = $path; break }
                }
                $pattern = Get-ArkanoProperty $detect 'displayName'
                if (-not $icon -and $pattern) {
                    $entry = $installed | Where-Object { $_.DisplayName -match $pattern -and $_.PSObject.Properties['DisplayIcon'] -and $_.DisplayIcon } | Select-Object -First 1
                    if ($entry) { $icon = (($entry.DisplayIcon -split ',')[0]).Trim('" ') }
                }
            }
            [pscustomobject]@{
                Id          = $s.id
                Name        = $s.name
                Category    = [string]$s.category
                Notes       = [string](Get-ArkanoProperty $s 'notes')
                Installed   = $isInstalled
                Compatible  = -not $reason
                Reason      = [string]$reason
                Recommended = @(Get-ArkanoProperty $s 'recommendedTiers') -contains 'VIP'
                IconPath    = [string]$icon
            }
        }
        """;

    private readonly ObservableCollection<SoftwareItem> _items = [];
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
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(CatalogScript);
            foreach (var o in output)
            {
                _items.Add(new SoftwareItem
                {
                    Id = o.Str("Id"),
                    Name = L.Bot(o.Str("Name")),
                    Category = o.Str("Category"),
                    Notes = L.Bot(o.Str("Notes")),
                    Installed = o.Bool("Installed"),
                    Compatible = o.Bool("Compatible"),
                    IncompatibleReason = L.Bot(o.Str("Reason")),
                    RecommendedForPlus = o.Bool("Recommended"),
                    IconPath = o.Str("IconPath"),
                });
            }
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude cargar el catálogo de programas"), ex.Message);
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
        foreach (var item in _items)
        {
            item.Logo = await LoadLogoAsync(item);
        }
    }

    // 1) Logotipo incluido con la app (Assets\Logos\<id>.png); 2) icono del programa instalado; 3) monograma.
    private static async Task<Microsoft.UI.Xaml.Media.ImageSource?> LoadLogoAsync(SoftwareItem item)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "Assets", "Logos", item.Id + ".png");
        if (File.Exists(bundled))
        {
            return new BitmapImage(new Uri(bundled));
        }
        if (item.IconPath.Length == 0 || !File.Exists(item.IconPath))
        {
            return null;
        }
        try
        {
            var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(item.IconPath);
            using var thumbnail = await file.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem, 96,
                Windows.Storage.FileProperties.ThumbnailOptions.ResizeThumbnail);
            if (thumbnail is null)
            {
                return null;
            }
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(thumbnail);
            return bitmap;
        }
        catch (Exception ex)
        {
            AppLog.Error($"No se pudo leer el icono de {item.Name}", ex);
            return null;
        }
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SoftwareItem item } || _installing)
        {
            return;
        }

        if (item.RecommendedForPlus && !await Dialogs.ConfirmAsync(XamlRoot, L.F("¿Instalar {0}?", item.Name),
                L.T("Esta opción está recomendada sólo para ArkanoidOS + (Plus) y VIP. En otras ediciones puede consumir más recursos de los esperados."),
                L.T("Instalar de todos modos")))
        {
            return;
        }

        _installing = true;
        item.IsBusy = true;
        try
        {
            var result = await Operation.RunAsync(L.F("Instalando {0}...", item.Name), "Install-ArkanoSoftware",
                new Dictionary<string, object> { ["Id"] = item.Id });
            if (result.Success)
            {
                item.Installed = true;
                RecentService.Add(L.F("Instalar {0}", item.Name), "\uE896", "Software");
            }
            if (result.ManualUrl is { } url)
            {
                await Windows.System.Launcher.LaunchUriAsync(new Uri(url));
            }
        }
        finally
        {
            item.IsBusy = false;
            _installing = false;
        }
    }
}
