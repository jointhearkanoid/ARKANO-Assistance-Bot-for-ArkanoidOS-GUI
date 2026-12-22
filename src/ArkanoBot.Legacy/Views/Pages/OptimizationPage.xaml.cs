using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public partial class OptimizationPage : Page, IArkanoPage
{
    private const string CatalogScript = """
        $si = (Get-ArkanoContext).SystemInfo
        foreach ($c in @((Get-ArkanoData -Name 'tweaks').categories)) {
            [pscustomobject]@{ Kind = 'Category'; Id = $c.id; Name = $c.name; Description = $c.description }
        }
        foreach ($t in Get-ArkanoTweakCatalog) {
            $reason = Test-ArkanoTweakCompatibility -Tweak $t
            [pscustomobject]@{
                Kind        = 'Tweak'
                Id          = $t.id
                Name        = $t.name
                Category    = [string](Get-ArkanoProperty $t 'category')
                Risk        = [string]$t.risk
                Description = (@($t.description) -join ' ')
                Compatible  = -not $reason
                Reason      = [string]$reason
                WarnTier    = (@(Get-ArkanoProperty $t 'warnTiers') -contains $si.ArkanoidTier)
                Tier        = [string]$si.ArkanoidTier
            }
        }
        """;

    private const double CardWidth = 300;

    private UniformGrid? _grid;
    private bool _loaded;

    public OptimizationPage()
    {
        InitializeComponent();
        ErrorBar.IsOpen = false;
        if (OsInfo.Build < 9200)
        {
            // Windows 7 no tiene apps de la Tienda, y su Administrador de tareas no gestiona el inicio.
            BloatRow.Description = L.T("No disponible en Windows 7: no tiene apps de la Tienda que desinstalar.");
            BloatRow.IsEnabled = false;
            StartupRow.Description = L.T("Elige qué programas se inician con Windows (igual que en la Configuración del sistema, msconfig).");
        }
    }

    /// <summary>Catálogo cargado (lo reutilizan las páginas de categoría).</summary>
    public static IReadOnlyList<TweakCategory> Categories { get; private set; } = [];

    /// <summary>Olvida el catálogo para volver a cargarlo (al cambiar de idioma).</summary>
    public static void ResetCatalog() => Categories = [];

    public static async Task<IReadOnlyList<TweakCategory>> LoadCatalogAsync()
    {
        if (Categories.Count > 0)
        {
            return Categories;
        }
        var output = await ArkanoBotService.Instance.InvokeScriptAsync(CatalogScript);
        var tweaks = output.Where(o => o.Str("Kind") == "Tweak").Select(TweakItem.FromPSObject).ToList();
        var categories = output.Where(o => o.Str("Kind") == "Category").Select(o => new TweakCategory
        {
            Id = o.Str("Id"),
            Name = L.Bot(o.Str("Name")),
            Description = L.Bot(o.Str("Description")),
        }).ToList();
        foreach (var t in tweaks)
        {
            var category = categories.FirstOrDefault(c => c.Id == t.Category);
            if (category is null)
            {
                category = new TweakCategory { Id = "other", Name = L.T("Otros"), Description = L.T("Otros ajustes.") };
                categories.Add(category);
            }
            category.Tweaks.Add(t);
        }
        Categories = categories.Where(c => c.Tweaks.Count > 0).ToList();
        return Categories;
    }

    public async void OnNavigatedTo(object? parameter)
    {
        if (_loaded)
        {
            return;
        }
        try
        {
            CategoryList.ItemsSource = await LoadCatalogAsync();
            _loaded = true;
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void Grid_Loaded(object sender, RoutedEventArgs e)
    {
        _grid = (UniformGrid)sender;
        UpdateColumns();
    }

    private void CategoryList_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateColumns();

    private void UpdateColumns()
    {
        if (_grid is not null && CategoryList.ActualWidth > 0)
        {
            _grid.Columns = Math.Max(1, (int)(CategoryList.ActualWidth / CardWidth));
        }
    }

    private void Category_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CardAction { Tag: TweakCategory category })
        {
            Shell.Navigate(typeof(TweakGroupPage), category);
        }
    }

    private void Backups_Click(object sender, RoutedEventArgs e) => Shell.Navigate(typeof(BackupsPage));

    private void Startup_Click(object sender, RoutedEventArgs e) => Shell.Navigate(typeof(StartupAppsPage));

    private void Bloat_Click(object sender, RoutedEventArgs e) => Shell.Navigate(typeof(BloatAppsPage));
}
