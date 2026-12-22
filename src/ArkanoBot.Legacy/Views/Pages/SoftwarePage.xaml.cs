using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;

namespace ArkanoBot.Views.Pages;

public partial class SoftwarePage : Page, IArkanoPage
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

    private const double CardWidth = 270;

    private readonly ObservableCollection<SoftwareItem> _items = [];
    private UniformGrid? _grid;
    private bool _installing;

    public SoftwarePage()
    {
        InitializeComponent();
        SoftwareList.ItemsSource = _items;
    }

    private void Grid_Loaded(object sender, RoutedEventArgs e)
    {
        _grid = (UniformGrid)sender;
        UpdateColumns();
    }

    private void SoftwareList_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateColumns();

    private void UpdateColumns()
    {
        if (_grid is not null && SoftwareList.ActualWidth > 0)
        {
            _grid.Columns = Math.Max(1, (int)(SoftwareList.ActualWidth / CardWidth));
        }
    }

    public async void OnNavigatedTo(object? parameter)
    {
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
            LoadingRing.Visibility = Visibility.Collapsed;
        }
        foreach (var item in _items)
        {
            item.Logo = LoadLogo(item);
        }
    }

    // 1) Logotipo incluido con la app (Assets\Logos\<id>.png); 2) icono del programa instalado; 3) monograma.
    private static ImageSource? LoadLogo(SoftwareItem item)
    {
        try
        {
            var bundled = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Logos", item.Id + ".png");
            if (File.Exists(bundled))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(bundled);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 112;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            if (item.IconPath.Length == 0 || !File.Exists(item.IconPath))
            {
                return null;
            }
            // Icono asociado del ejecutable (32 px). La API de miniaturas de WinRT no existe en Windows 7.
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(item.IconPath);
            if (icon is null)
            {
                return null;
            }
            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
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

        if (item.RecommendedForPlus && !await Dialogs.ConfirmAsync(L.F("¿Instalar {0}?", item.Name),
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
            }
            if (result.ManualUrl is { } url)
            {
                Dialogs.Open(url);
            }
        }
        finally
        {
            item.IsBusy = false;
            _installing = false;
        }
    }
}
