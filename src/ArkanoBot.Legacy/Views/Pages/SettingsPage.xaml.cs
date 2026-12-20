using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArkanoBot.Services;

namespace ArkanoBot.Views.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Fill();
    }

    private string EngineLine
    {
        get
        {
            var engine = ArkanoBotService.Instance;
            var installed = PowerShellRuntime.InstalledVersion ?? "no encontrado (sólo 2.0 o ninguno)";
            return engine.IsReady
                ? $"{installed} · motor listo"
                : $"{installed} · motor {(PowerShellRuntime.IsSupportedInstalled ? "iniciando o con error" : "no disponible")}";
        }
    }

    private string DisplayLine
    {
        get
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var tier = RenderCapability.Tier >> 16;
            return $"{SystemParameters.PrimaryScreenWidth * dpi.DpiScaleX:0}×{SystemParameters.PrimaryScreenHeight * dpi.DpiScaleY:0} · " +
                   $"escala {dpi.DpiScaleX:P0} · aceleración gráfica nivel {tier} de 2";
        }
    }

    private void Fill()
    {
        AppVersionText.Text = $"Versión {AppInfo.Version} (WPF)";
        OsText.Text = OsInfo.Summary;
        DotNetText.Text = OsInfo.DotNetFramework;
        PowerShellText.Text = EngineLine;
        DisplayText.Text = DisplayLine;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        var text = new StringBuilder()
            .AppendLine($"ARKANO {AppInfo.Version} (WPF, {(Environment.Is64BitProcess ? "64" : "32")} bits)")
            .AppendLine($"Windows: {OsInfo.Summary}")
            .AppendLine($".NET: {OsInfo.DotNetFramework}")
            .AppendLine($"Windows PowerShell: {EngineLine}")
            .AppendLine($"Pantalla: {DisplayLine}")
            .AppendLine($"Registros: {AppLog.LogFolder}")
            .ToString();
        try
        {
            Clipboard.SetText(text);
            CopyButton.Content = "Copiado";
        }
        catch (Exception ex)
        {
            // El portapapeles puede estar ocupado por otra aplicación.
            AppLog.Warn($"No se pudo copiar el diagnóstico: {ex.Message}");
            CopyButton.Content = "Inténtalo de nuevo";
        }
    }

    private void OpenLogs_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppLog.LogFolder}\"") { UseShellExecute = true });
}
