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
    private static readonly (string Text, string Tag)[] SearchIndex =
    [
        ("Panel de control", "Dashboard"), ("Especificaciones del equipo", "Dashboard"),
        ("Programas", "Software"), ("Instalar programas", "Software"), ("Google Chrome", "Software"), ("Mozilla Firefox", "Software"),
        ("VLC Media Player", "Software"), ("7-Zip", "Software"), ("Rainmeter", "Software"), ("PowerToys", "Software"),
        ("Personalización", "Personalization"), ("Modo oscuro", "Personalization"), ("Modo claro", "Personalization"),
        ("Color de énfasis", "Personalization"), ("Transparencia", "Personalization"), ("Fuente del sistema", "Personalization"),
        ("Temas de ArkanoidOS", "Personalization"), ("Sugerencias en Inicio", "Personalization"),
        ("Skins de Rainmeter", "Personalization"), ("Barra de tareas", "Personalization"),
        ("Optimización", "Optimization"), ("Telemetría", "Optimization"), ("Windows Defender", "Optimization"),
        ("Rocket Boost", "Optimization"), ("Game Bar", "Optimization"), ("Conexión a Internet", "Optimization"),
        ("Revertir ajustes", "Optimization"), ("Programas de inicio", "Optimization"), ("Apps preinstaladas", "Optimization"),
        ("Caja de herramientas", "Toolbox"), ("SFC", "Toolbox"), ("DISM", "Toolbox"), ("CHKDSK", "Toolbox"), ("DISKPART", "Toolbox"),
        ("Liberar espacio en disco", "Toolbox"), ("Activar Office", "Toolbox"), ("Archivos temporales", "Toolbox"),
        ("Controladores", "Toolbox"), ("Dirección IP", "Toolbox"), ("Caché del DNS", "Toolbox"), ("Ping", "Toolbox"),
        ("Formatear unidades", "Toolbox"), ("Procesos", "Toolbox"), ("Benchmark (WinSAT)", "Toolbox"),
        ("Protección del sistema", "Protection"), ("Punto de restauración", "Protection"), ("Restaurar sistema", "Protection"),
        ("Configuración", "Settings"), ("Tema de la aplicación", "Settings"),
    ];

    public ShellPage()
    {
        InitializeComponent();
        Current = this;
        Loaded += (_, _) =>
        {
            if (ContentFrame.Content is null)
            {
                NavView.SelectedItem = NavView.MenuItems[0];
            }
        };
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
    private static readonly Dictionary<string, (string Title, string Glyph)> SectionInfo = new()
    {
        ["Software"] = ("Programas", "\uE896"),
        ["Personalization"] = ("Personalización", "\uE771"),
        ["Optimization"] = ("Optimización", "\uEC4A"),
        ["Toolbox"] = ("Caja de herramientas", "\uE90F"),
        ["Protection"] = ("Protección del sistema", "\uEA18"),
    };

    private static readonly Dictionary<Type, (string Name, string Title, string Glyph)> SubPageInfo = new()
    {
        [typeof(BackupsPage)] = ("Backups", "Revertir ajustes aplicados", "\uE7A7"),
        [typeof(StartupAppsPage)] = ("Startup", "Programas de inicio", "\uE7E8"),
        [typeof(BloatAppsPage)] = ("Bloat", "Apps preinstaladas no deseadas", "\uE74D"),
        [typeof(ProcessesPage)] = ("Processes", "Procesos activos", "\uE9D9"),
        [typeof(OfficePage)] = ("Office", "Activar Office", "\uE8A5"),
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
            RecentService.Add($"Optimización: {category.Name}", category.Glyph, tag, $"category:{category.Id}");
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
