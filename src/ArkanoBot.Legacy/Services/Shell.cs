using Wpf.Ui.Controls;

namespace ArkanoBot.Services;

/// <summary>
/// Página que recibe un parámetro al navegar (como OnNavigatedTo en WinUI). Se llama cada vez que la página
/// se muestra, tanto si es nueva como si vuelve desde una subpágina.
/// </summary>
public interface IArkanoPage
{
    void OnNavigatedTo(object? parameter);
}

/// <summary>
/// Navegación entre secciones y subpáginas (Optimización → categoría → tweak, Caja de herramientas → Office...).
/// Lleva su propio historial con los parámetros de cada página, para que "Volver" restaure la anterior
/// tal como estaba.
/// </summary>
public static class Shell
{
    private static readonly Stack<(Type Page, object? Parameter)> History = new();
    private static NavigationView? _navigation;
    private static (Type Page, object? Parameter)? _current;
    private static bool _internal;

    public static void Attach(NavigationView navigation)
    {
        _navigation = navigation;
        navigation.Navigated += (_, e) =>
        {
            if (!_internal)
            {
                // Navegación desde el menú lateral: empieza un historial nuevo.
                History.Clear();
                _current = e.Page is null ? null : (e.Page.GetType(), null);
            }
            if (e.Page is IArkanoPage page)
            {
                page.OnNavigatedTo(_current?.Parameter);
            }
        };
    }

    public static bool CanGoBack => History.Count > 0;

    /// <summary>Abre una subpágina dentro del área de contenido.</summary>
    public static void Navigate(Type pageType, object? parameter = null)
    {
        if (_current is { } current)
        {
            History.Push(current);
        }
        Go(pageType, parameter);
    }

    public static void GoBack()
    {
        if (History.Count > 0)
        {
            var (page, parameter) = History.Pop();
            Go(page, parameter);
        }
    }

    private static void Go(Type pageType, object? parameter)
    {
        if (_navigation is null)
        {
            return;
        }
        _current = (pageType, parameter);
        _internal = true;
        try
        {
            _navigation.Navigate(pageType);
        }
        finally
        {
            _internal = false;
        }
    }
}
