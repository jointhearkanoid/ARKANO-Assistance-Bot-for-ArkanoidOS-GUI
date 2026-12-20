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
