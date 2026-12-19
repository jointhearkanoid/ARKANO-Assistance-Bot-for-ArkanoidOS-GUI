using ArkanoBot.Services;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

/// <summary>Página provisional de las secciones que aún se están conectando a la GUI.</summary>
public sealed partial class SectionPage : Page
{
    private sealed record Section(string Title, string Subtitle, string Description, string[] Features);

    private static readonly Dictionary<string, Section> Sections = new()
    {
        ["Personalization"] = new("Personalización", "Configurar el aspecto del sistema",
            "Ajusta la apariencia de ArkanoidOS sin tener que buscar entre menús.",
            [
                "Activar el modo oscuro o claro para todas las aplicaciones",
                "Activar / desactivar los efectos de transparencia",
                "Cambiar el color de énfasis del sistema",
                "Aplicar los temas para Windows oficiales de ArkanoidOS",
                "Desactivar \"Mostrar sugerencias ocasionalmente en Inicio\"",
                "Cambiar la fuente del sistema",
                "Instalar skin de Rainmeter (sólo si está instalado)",
                "Cambiar la alineación de la barra de tareas (sólo ArkanoidOS 11)",
            ]),
        ["Optimization"] = new("Optimización", "Optimizar el sistema",
            "Ajustes de rendimiento, privacidad y servicios aplicados con los archivos .reg de ArkanoidOS. Cada ajuste crea una copia de seguridad que se puede revertir.",
            []),
        ["Toolbox"] = new("Caja de herramientas", "Caja de Herramientas de ArkanoidOS",
            "Las herramientas de mantenimiento y reparación de Windows, reunidas en un solo lugar.",
            [
                "Ejecutar CHKDSK", "Ejecutar la herramienta SFC (System File Checker)",
                "Escanear el sistema en busca de daños (DISM /ScanHealth)", "Escanear y reparar el sistema (DISM /RestoreHealth)",
                "Ejecutar DISKPART", "Liberar espacio en disco (cleanmgr)", "Activar Office (OSPP.VBS)",
                "Conoce tu IP (ipconfig)", "Limpiar la caché del DNS", "Formatear unidades",
                "Lista de procesos activos", "Terminar procesos o árboles de procesos", "Benchmark del PC (WinSAT)",
                "Controladores: método DriversCloud", "Controladores: método Intel DSA",
                "Ping de la red (google.com)", "Limpiar archivos temporales",
            ]),
        ["Protection"] = new("Protección del sistema", "Protección del sistema y puntos de restauración",
            "Activa la Protección del sistema en la unidad de ArkanoidOS para crear puntos de restauración y volver atrás si algo sale mal.",
            [
                "Activar la Protección del sistema", "Crear un punto de restauración",
                "Ver los puntos de restauración existentes", "Abrir Restaurar sistema",
            ]),
    };

    public SectionPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not string tag || !Sections.TryGetValue(tag, out var section))
        {
            return;
        }
        SectionText.Text = section.Title;
        TitleText.Text = section.Subtitle;
        DescriptionText.Text = section.Description;
        FeatureList.ItemsSource = section.Features;

        // La lista de ajustes de optimización se lee directamente del catálogo del bot (tweaks.json).
        if (tag == "Optimization")
        {
            try
            {
                var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoTweakCatalog");
                FeatureList.ItemsSource = output.Select(o => o.Properties["name"]?.Value?.ToString() ?? string.Empty).ToList();
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo leer el catálogo de ajustes", ex);
            }
        }
    }
}
