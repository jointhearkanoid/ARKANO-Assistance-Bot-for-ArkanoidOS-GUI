namespace ArkanoBot.Views.Onboarding;

/// <summary>
/// Diapositivas del asistente de bienvenida (Frames 2 a 6 del diseño de Figma). Las comparten la app WinUI y
/// la WPF. Art es el nombre de la ilustración en Assets\Onboarding.
/// </summary>
internal sealed class OnboardingSlide(string art, string title, string? highlight, string body)
{
    public string Art { get; } = art;
    public string Title { get; } = title;
    public string? Highlight { get; } = highlight;
    public string Body { get; } = body;

    /// <summary>En el idioma en uso.</summary>
    public static OnboardingSlide[] All =>
    [
        new("Programs", L.T("Todo en uno. Se acabaron las descargas manuales."), null,
            L.T("Con sólo tenerme instalado, ¡no necesitas descargar e instalar a mano tus programas favoritos! Soy un bot casi todo en uno: instalo los programas más comunes y usados para que empieces con tu ArkanoidOS recién instalado, o para cuando necesites programas nuevos aunque lleves tiempo usándolo.\nEs tan sencillo como elegir el programa, pulsar Instalar ¡y listo! Yo me encargo del trabajo duro ;)")),
        new("Personalization", L.T("Un sistema a tu medida. Ahora más fácil que nunca."), null,
            L.T("Atrás quedaron los días de seguir procedimientos complicados (y algunos arriesgados) para tener un Windows a tu gusto. ¿Qué te parece? ¡También soy el mecánico de tu sistema! Cosas sencillas como cambiar entre los modos oscuro y claro, los efectos de transparencia, los colores de énfasis o la fuente del sistema ahora son mucho más fáciles.\nDime qué necesitas y yo lo haré dentro del sistema sin que tengas que mover nada :)")),
        new("Performance", L.T("De 500 MB de RAM disponibles... "), L.T("a 3 GB de RAM disponibles."),
            L.T("Te cubro la espalda con el rendimiento de tu PC. Si te ves en un apuro, ven a mí y quitaré de en medio a esos molestos devoradores de recursos. Trabaja más, crea más, juega más, estudia más y sé más tú; preocúpate menos por arreglar los problemas de rendimiento por tu cuenta.")),
        new("Toolbox", L.T("Haz que el rendimiento de tu PC sea un plus. Una caja de herramientas siempre a mano."), null,
            L.T("¿Sabías que tu Windows esconde en sus entrañas herramientas utilísimas para sacarle el máximo partido? Pues... ¡las he reunido en una práctica caja de herramientas! También la dejo en tus manos, para que la uses a través de mí cuando la necesites.\n¡Las funciones avanzadas de tu PC no tienen por qué ser exclusivas ni difíciles de encontrar!")),
        new("Protection", L.T("Siempre a salvo de los imprevistos. Así debe ser tu experiencia con ArkanoidOS."), null,
            L.T("¡Quien usa bien ArkanoidOS siempre va un paso por delante de los desastres y los imprevistos! Y como tu asistente dentro del sistema, eso también es parte de mi misión. Por eso te doy una forma rápida y fácil de activar la Protección del sistema: así puedes crear puntos de restauración y usarlos para recuperar tu PC si algo que yo haga causa estragos, si de pronto entra un virus o si algo sale mal por accidente y el sistema falla.\n\n¡Un dúo dinámico siempre por delante de los desastres!")),
    ];
}
