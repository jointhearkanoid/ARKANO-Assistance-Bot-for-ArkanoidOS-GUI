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
        foreach ($c in @((Get-ArkanoData -Name 'tweaks').categories)) {
            [pscustomobject]@{ Kind = 'Category'; Id = $c.id; Name = $c.name; Glyph = $c.glyph; Description = $c.description }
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

    private bool _loaded;

    public OptimizationPage()
    {
        InitializeComponent();
    }

    /// <summary>Catálogo cargado (lo reutilizan las páginas de grupo y la búsqueda de recientes).</summary>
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
            Glyph = char.ConvertFromUtf32(Convert.ToInt32(o.Str("Glyph"), 16)),
            Description = L.Bot(o.Str("Description")),
        }).ToList();
        foreach (var t in tweaks)
        {
            var category = categories.FirstOrDefault(c => c.Id == t.Category);
            if (category is null)
            {
                category = new TweakCategory { Id = "other", Name = L.T("Otros"), Glyph = "\uE712", Description = L.T("Otros ajustes.") };
                categories.Add(category);
            }
            category.Tweaks.Add(t);
        }
        Categories = categories.Where(c => c.Tweaks.Count > 0).ToList();
        return Categories;
    }

    public static TweakItem? FindTweak(string id) =>
        Categories.SelectMany(c => c.Tweaks).FirstOrDefault(t => t.Id == id);

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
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
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void Category_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TweakCategory category })
        {
            ShellPage.Current?.Navigate(typeof(TweakGroupPage), category);
        }
    }

    private void Backups_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(BackupsPage));

    private void Startup_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(StartupAppsPage));

    private void Bloat_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(BloatAppsPage));
}
