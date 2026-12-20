using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace ArkanoBot.Views.Pages;

/// <summary>
/// Sección que todavía no está conectada en la versión para Windows 7 y 8.1. Cada sección del menú tiene
/// su propia clase porque el menú de WPF UI reutiliza una página por tipo.
/// </summary>
public abstract class PendingSectionPage : Page
{
    protected PendingSectionPage(string title, string description, SymbolRegular symbol)
    {
        Title = title;
        var content = new StackPanel { Style = (Style)Application.Current.FindResource("PageContentStyle") };
        content.Children.Add(new TextBlock { Text = "ARKANO", Style = (Style)Application.Current.FindResource("PageSectionStyle") });
        content.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.FindResource("PageTitleStyle") });

        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = description,
            Style = (Style)Application.Current.FindResource("BodyStyle"),
        });
        body.Children.Add(new TextBlock
        {
            Text = "Esta sección se conectará en la siguiente etapa de la versión para Windows 7 y 8.1. " +
                   "Mientras tanto, la versión de consola (ARKANO.ps1) ofrece todas sus opciones.",
            Style = (Style)Application.Current.FindResource("SecondaryTextStyle"),
            Margin = new Thickness(0, 8, 0, 0),
        });
        var card = new CardControl
        {
            Header = body,
            Icon = new SymbolIcon { Symbol = symbol },
            Margin = new Thickness(0, 20, 0, 0),
        };
        content.Children.Add(card);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
    }
}

public sealed class SoftwarePage() : PendingSectionPage("Programas",
    "Instalación de navegadores, reproductores y utilidades con un clic.", SymbolRegular.Apps24);

public sealed class PersonalizationPage() : PendingSectionPage("Personalización",
    "Color de énfasis, temas oficiales de ArkanoidOS, Inicio y barra de tareas, fuente del sistema y Rainmeter.", SymbolRegular.PaintBrush24);

public sealed class OptimizationPage() : PendingSectionPage("Optimización",
    "Tweaks del Registro por categorías, aplicados completos o entrada por entrada, con copia de seguridad.", SymbolRegular.Gauge24);

public sealed class ToolboxPage() : PendingSectionPage("Caja de herramientas",
    "SFC, DISM, CHKDSK, limpieza, red y otras utilidades de Windows.", SymbolRegular.Toolbox24);

public sealed class ProtectionPage() : PendingSectionPage("Protección del sistema",
    "Protección del sistema y puntos de restauración, para volver atrás si algo sale mal.", SymbolRegular.ShieldCheckmark24);
