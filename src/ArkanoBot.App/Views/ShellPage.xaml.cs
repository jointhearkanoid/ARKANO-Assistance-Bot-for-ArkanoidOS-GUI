using ArkanoBot.Models;
using ArkanoBot.Services;
using ArkanoBot.Views.Pages;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views;

public sealed partial class ShellPage : Page
{
    private static readonly Dictionary<string, Type> Pages = new()
    {
        ["Dashboard"] = typeof(DashboardPage),
        ["Software"] = typeof(SoftwarePage),
        ["Personalization"] = typeof(PersonalizationPage),
        ["Optimization"] = typeof(OptimizationPage),
        ["Toolbox"] = typeof(ToolboxPage),
        ["Protection"] = typeof(ProtectionPage),
        ["Settings"] = typeof(SettingsPage),
    };

    // Subpáginas: la sección del menú lateral que queda resaltada al abrirlas.
    private static readonly Dictionary<Type, string> SubPageParents = new()
    {
        [typeof(TweakPage)] = "Optimization",
        [typeof(TweakGroupPage)] = "Optimization",
        [typeof(BackupsPage)] = "Optimization",
        [typeof(StartupAppsPage)] = "Optimization",
        [typeof(BloatAppsPage)] = "Optimization",
        [typeof(ProcessesPage)] = "Toolbox",
        [typeof(OfficePage)] = "Toolbox",
    };

    // Índice de búsqueda: texto -> sección
    private static (string Text, string Tag)[] SearchIndex =>
    [
        (L.T("Panel de control"), "Dashboard"), (L.T("Especificaciones del equipo"), "Dashboard"),
        (L.T("Programas"), "Software"), (L.T("Instalar programas"), "Software"), ("Google Chrome", "Software"), ("Mozilla Firefox", "Software"),
        ("VLC Media Player", "Software"), ("7-Zip", "Software"), ("Rainmeter", "Software"), ("PowerToys", "Software"),
        (L.T("Personalización"), "Personalization"), (L.T("Modo oscuro"), "Personalization"), (L.T("Modo claro"), "Personalization"),
        (L.T("Color de énfasis"), "Personalization"), (L.T("Transparencia"), "Personalization"), (L.T("Fuente del sistema"), "Personalization"),
        (L.T("Temas de ArkanoidOS"), "Personalization"), (L.T("Sugerencias en Inicio"), "Personalization"),
        (L.T("Skins de Rainmeter"), "Personalization"), (L.T("Barra de tareas"), "Personalization"),
        (L.T("Optimización"), "Optimization"), (L.T("Telemetría"), "Optimization"), ("Windows Defender", "Optimization"),
        ("Rocket Boost", "Optimization"), ("Game Bar", "Optimization"), (L.T("Conexión a Internet"), "Optimization"),
        (L.T("Revertir ajustes"), "Optimization"), (L.T("Programas de inicio"), "Optimization"), (L.T("Apps preinstaladas"), "Optimization"),
        (L.T("Caja de herramientas"), "Toolbox"), ("SFC", "Toolbox"), ("DISM", "Toolbox"), ("CHKDSK", "Toolbox"), ("DISKPART", "Toolbox"),
        (L.T("Liberar espacio en disco"), "Toolbox"), (L.T("Activar Office"), "Toolbox"), (L.T("Archivos temporales"), "Toolbox"),
        (L.T("Controladores"), "Toolbox"), (L.T("Dirección IP"), "Toolbox"), (L.T("Caché del DNS"), "Toolbox"), ("Ping", "Toolbox"),
        (L.T("Formatear unidades"), "Toolbox"), (L.T("Procesos"), "Toolbox"), ("Benchmark (WinSAT)", "Toolbox"),
        (L.T("Protección del sistema"), "Protection"), (L.T("Punto de restauración"), "Protection"), (L.T("Restaurar sistema"), "Protection"),
        (L.T("Configuración"), "Settings"), (L.T("Tema de la aplicación"), "Settings"), (L.T("Idioma"), "Settings"),
    ];

    private bool _startInSettings;

    public ShellPage()
    {
        InitializeComponent();
        Current = this;
        Loaded += (_, _) =>
        {
            if (ContentFrame.Content is null)
            {
                NavView.SelectedItem = _startInSettings ? NavView.SettingsItem : NavView.MenuItems[0];
            }
        };
    }

    // Al cambiar de idioma, el shell se crea de nuevo y se vuelve a Configuración.
    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _startInSettings = e.Parameter as string == "Settings";
    }

    /// <summary>Shell activo (para que las páginas abran subpáginas).</summary>
    public static ShellPage? Current { get; private set; }

    /// <summary>Abre una subpágina dentro del área de contenido.</summary>
    public void Navigate(Type pageType, object? parameter = null) =>
        ContentFrame.Navigate(pageType, parameter, new DrillInNavigationTransitionInfo());

    public void GoBack()
    {
        if (ContentFrame.CanGoBack)
        {
            ContentFrame.GoBack();
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var tag = args.IsSettingsSelected ? "Settings" : (args.SelectedItemContainer?.Tag as string);
        if (tag is not null)
        {
            NavigateTo(tag, args.RecommendedNavigationTransitionInfo);
        }
    }

    // Al pulsar la sección ya seleccionada estando en una de sus subpáginas, volver a la sección.
    private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        var tag = args.IsSettingsInvoked ? "Settings" : (args.InvokedItemContainer?.Tag as string);
        if (tag is not null && SubPageParents.ContainsKey(ContentFrame.SourcePageType))
        {
            NavigateTo(tag, args.RecommendedNavigationTransitionInfo);
        }
    }

    private void NavigateTo(string tag, NavigationTransitionInfo? transition = null)
    {
        if (!Pages.TryGetValue(tag, out var pageType))
        {
            return;
        }
        var current = ContentFrame.Content as Microsoft.UI.Xaml.FrameworkElement;
        if (ContentFrame.SourcePageType == pageType && Equals(current?.Tag, tag))
        {
            return;
        }
        ContentFrame.Navigate(pageType, tag, transition ?? new EntranceNavigationTransitionInfo());
    }

    private void ContentFrame_Navigated(object sender, NavigationEventArgs e)
    {
        string? tag = e.Parameter as string;
        if (tag is null || !Pages.ContainsKey(tag))
        {
            tag = SubPageParents.GetValueOrDefault(e.SourcePageType);
        }
        if (ContentFrame.Content is Microsoft.UI.Xaml.FrameworkElement page)
        {
            page.Tag = e.Parameter as string == tag ? tag : null;
        }
        if (tag == "Settings")
        {
            NavView.SelectedItem = NavView.SettingsItem;
            return;
        }
        NavView.SelectedItem = NavView.MenuItems.OfType<NavigationViewItem>().FirstOrDefault(i => Equals(i.Tag, tag));
        if (e.NavigationMode == NavigationMode.New)
        {
            RecordRecent(e.SourcePageType, e.Parameter, tag);
        }
    }

    // --- Usado recientemente --------------------------------------------------------------
    private static Dictionary<string, (string Title, string Glyph)> SectionInfo => new()
    {
        ["Software"] = (L.T("Programas"), "\uE896"),
        ["Personalization"] = (L.T("Personalización"), "\uE771"),
        ["Optimization"] = (L.T("Optimización"), "\uEC4A"),
        ["Toolbox"] = (L.T("Caja de herramientas"), "\uE90F"),
        ["Protection"] = (L.T("Protección del sistema"), "\uEA18"),
    };

    private static Dictionary<Type, (string Name, string Title, string Glyph)> SubPageInfo => new()
    {
        [typeof(BackupsPage)] = ("Backups", L.T("Revertir ajustes aplicados"), "\uE7A7"),
        [typeof(StartupAppsPage)] = ("Startup", L.T("Programas de inicio"), "\uE7E8"),
        [typeof(BloatAppsPage)] = ("Bloat", L.T("Apps preinstaladas no deseadas"), "\uE74D"),
        [typeof(ProcessesPage)] = ("Processes", L.T("Procesos activos"), "\uE9D9"),
        [typeof(OfficePage)] = ("Office", L.T("Activar Office"), "\uE8A5"),
    };

    private static void RecordRecent(Type pageType, object? parameter, string? tag)
    {
        if (tag is null)
        {
            return;
        }
        if (parameter is TweakItem tweak)
        {
            RecentService.Add(tweak.Name, "\uE713", tag, $"tweak:{tweak.Id}");
        }
        else if (parameter is TweakCategory category)
        {
            RecentService.Add(L.F("Optimización: {0}", category.Name), category.Glyph, tag, $"category:{category.Id}");
        }
        else if (SubPageInfo.TryGetValue(pageType, out var sub))
        {
            RecentService.Add(sub.Title, sub.Glyph, tag, $"page:{sub.Name}");
        }
        else if (SectionInfo.TryGetValue(tag, out var section) && Equals(parameter, tag))
        {
            RecentService.Add(section.Title, section.Glyph, tag);
        }
    }

    /// <summary>Abre un elemento de "Usado recientemente".</summary>
    public async void OpenRecent(RecentEntry entry)
    {
        var parts = entry.Target.Split(':', 2);
        try
        {
            switch (parts[0])
            {
                case "tweak" or "category" when parts.Length == 2:
                    var categories = await OptimizationPage.LoadCatalogAsync();
                    if (parts[0] == "tweak" && OptimizationPage.FindTweak(parts[1]) is { } tweak)
                    {
                        Navigate(typeof(TweakPage), tweak);
                        return;
                    }
                    if (categories.FirstOrDefault(c => c.Id == parts[1]) is { } category)
                    {
                        Navigate(typeof(TweakGroupPage), category);
                        return;
                    }
                    break;
                case "page" when parts.Length == 2:
                    var page = SubPageInfo.FirstOrDefault(p => p.Value.Name == parts[1]).Key;
                    if (page is not null)
                    {
                        Navigate(page);
                        return;
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo abrir el elemento reciente", ex);
        }
        NavigateTo(entry.Tag);
    }

    private void NavView_BackRequested(NavigationView sender, NavigationViewBackRequestedEventArgs args) => GoBack();

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
        {
            return;
        }
        var query = sender.Text.Trim();
        sender.ItemsSource = query.Length == 0
            ? null
            : SearchIndex.Where(s => s.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                         .Select(s => s.Text).Distinct().Take(8).ToList();
    }

    private void SearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args) =>
        sender.Text = args.SelectedItem?.ToString() ?? string.Empty;

    private void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var text = args.ChosenSuggestion?.ToString() ?? sender.Text;
        var match = SearchIndex.FirstOrDefault(s => s.Text.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (match.Tag is not null)
        {
            NavigateTo(match.Tag);
        }
    }
}
