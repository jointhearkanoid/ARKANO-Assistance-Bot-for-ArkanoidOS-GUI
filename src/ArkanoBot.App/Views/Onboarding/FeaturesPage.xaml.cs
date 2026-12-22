using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class FeaturesPage : Page
{
    private sealed record Slide(string Title, string? Highlight, string Body);

    // Textos de los Frames 2 a 6 del diseño de Figma.
    private static Slide[] Slides =>
    [
        new(L.T("Todo en uno. Se acabaron las descargas manuales."), null,
            L.T("Con sólo tenerme instalado, ¡no necesitas descargar e instalar a mano tus programas favoritos! Soy un bot casi todo en uno: instalo los programas más comunes y usados para que empieces con tu ArkanoidOS recién instalado, o para cuando necesites programas nuevos aunque lleves tiempo usándolo.\nEs tan sencillo como elegir el programa, pulsar Instalar ¡y listo! Yo me encargo del trabajo duro ;)")),
        new(L.T("Un sistema a tu medida. Ahora más fácil que nunca."), null,
            L.T("Atrás quedaron los días de seguir procedimientos complicados (y algunos arriesgados) para tener un Windows a tu gusto. ¿Qué te parece? ¡También soy el mecánico de tu sistema! Cosas sencillas como cambiar entre los modos oscuro y claro, los efectos de transparencia, los colores de énfasis o la fuente del sistema ahora son mucho más fáciles.\nDime qué necesitas y yo lo haré dentro del sistema sin que tengas que mover nada :)")),
        new(L.T("De 500 MB de RAM disponibles... "), L.T("a 3 GB de RAM disponibles."),
            L.T("Te cubro la espalda con el rendimiento de tu PC. Si te ves en un apuro, ven a mí y quitaré de en medio a esos molestos devoradores de recursos. Trabaja más, crea más, juega más, estudia más y sé más tú; preocúpate menos por arreglar los problemas de rendimiento por tu cuenta.")),
        new(L.T("Haz que el rendimiento de tu PC sea un plus. Una caja de herramientas siempre a mano."), null,
            L.T("¿Sabías que tu Windows esconde en sus entrañas herramientas utilísimas para sacarle el máximo partido? Pues... ¡las he reunido en una práctica caja de herramientas! También la dejo en tus manos, para que la uses a través de mí cuando la necesites.\n¡Las funciones avanzadas de tu PC no tienen por qué ser exclusivas ni difíciles de encontrar!")),
        new(L.T("Siempre a salvo de los imprevistos. Así debe ser tu experiencia con ArkanoidOS."), null,
            L.T("¡Quien usa bien ArkanoidOS siempre va un paso por delante de los desastres y los imprevistos! Y como tu asistente dentro del sistema, eso también es parte de mi misión. Por eso te doy una forma rápida y fácil de activar la Protección del sistema: así puedes crear puntos de restauración y usarlos para recuperar tu PC si algo que yo haga causa estragos, si de pronto entra un virus o si algo sale mal por accidente y el sistema falla.\n\n¡Un dúo dinámico siempre por delante de los desastres!")),
    ];

    private int _index = -1;

    public FeaturesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { ShowSlide(0); Focus(FocusState.Programmatic); };
    }

    private void ShowSlide(int index)
    {
        if (index == _index)
        {
            return;
        }
        _index = index;
        SlideHost.Content = BuildSlide(Slides[index]);
        if (Pager.SelectedPageIndex != index)
        {
            Pager.SelectedPageIndex = index;
        }
    }

    private FrameworkElement BuildSlide(Slide slide)
    {
        var title = new TextBlock { Style = (Style)Application.Current.Resources["OnboardingTitleStyle"] };
        title.Inlines.Add(new Run { Text = slide.Title });
        if (slide.Highlight is not null)
        {
            var underline = new Underline();
            underline.Inlines.Add(new Run { Text = slide.Highlight });
            var span = new Span { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["ArkanoHighlightBrush"] };
            span.Inlines.Add(underline);
            title.Inlines.Add(span);
        }

        var body = new StackPanel { Spacing = 8 };
        foreach (var paragraph in slide.Body.Split('\n'))
        {
            body.Children.Add(new TextBlock
            {
                Style = (Style)Application.Current.Resources["OnboardingBodyStyle"],
                Text = paragraph,
            });
        }

        var panel = new StackPanel { Spacing = 16, MaxWidth = 900 };
        panel.Children.Add(title);
        panel.Children.Add(body);
        return panel;
    }

    private void Previous_Click(object sender, RoutedEventArgs e) => GoPrevious();

    private void Next_Click(object sender, RoutedEventArgs e) => GoNext();

    private void GoPrevious()
    {
        if (_index == 0)
        {
            App.MainWindow?.NavigateRoot(typeof(WelcomePage), slideFromRight: false);
        }
        else
        {
            ShowSlide(_index - 1);
        }
    }

    private void GoNext()
    {
        if (_index == Slides.Length - 1)
        {
            App.MainWindow?.NavigateRoot(typeof(ReadyPage));
        }
        else
        {
            ShowSlide(_index + 1);
        }
    }

    private void Pager_SelectedIndexChanged(PipsPager sender, PipsPagerSelectedIndexChangedEventArgs args) =>
        ShowSlide(sender.SelectedPageIndex);

    private void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Left) { GoPrevious(); e.Handled = true; }
        else if (e.Key == VirtualKey.Right) { GoNext(); e.Handled = true; }
    }
}
