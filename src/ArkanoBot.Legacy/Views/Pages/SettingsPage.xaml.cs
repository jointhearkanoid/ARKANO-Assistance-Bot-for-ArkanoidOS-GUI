using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArkanoBot.Services;

namespace ArkanoBot.Views.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        LanguageBox.SelectedItem = LanguageBox.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(i => Equals(i.Tag, LanguageSetting.Current)) ?? LanguageBox.Items[0];
        Loaded += (_, _) => Fill();
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageBox.SelectedItem is ComboBoxItem { Tag: string language } && language != LanguageSetting.Current)
        {
            // Se deja que la lista desplegable se cierre antes de volver a crear la ventana.
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => App.ChangeLanguage(language)));
        }
    }

    private void ResetOnboarding_Click(object sender, RoutedEventArgs e) =>
        OnboardingBar.IsOpen = OnboardingSetting.Save(completed: false);

    private string EngineLine
    {
        get
        {
            var engine = ArkanoBotService.Instance;
            var installed = PowerShellRuntime.InstalledVersion ?? L.T("no encontrado (sólo 2.0 o ninguno)");
            return engine.IsReady
                ? L.F("{0} · motor listo", installed)
                : L.F("{0} · motor {1}", installed, (PowerShellRuntime.IsSupportedInstalled ? L.T("iniciando o con error") : L.T("no disponible")));
        }
    }

    private string DisplayLine
    {
        get
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var tier = RenderCapability.Tier >> 16;
            return L.F("{0:0}×{1:0} · escala {2:P0} · aceleración gráfica nivel {3} de 2", SystemParameters.PrimaryScreenWidth * dpi.DpiScaleX, SystemParameters.PrimaryScreenHeight * dpi.DpiScaleY, dpi.DpiScaleX, tier);
        }
    }

    private void Fill()
    {
        AppVersionText.Text = L.F("Versión {0} (WPF)", AppInfo.Version);
        OsText.Text = OsInfo.Summary;
        DotNetText.Text = OsInfo.DotNetFramework;
        PowerShellText.Text = EngineLine;
        DisplayText.Text = DisplayLine;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        var text = new StringBuilder()
            .AppendLine(L.F("ARKANO {0} (WPF, {1} bits)", AppInfo.Version, (Environment.Is64BitProcess ? "64" : "32")))
            .AppendLine($"Windows: {OsInfo.Summary}")
            .AppendLine($".NET: {OsInfo.DotNetFramework}")
            .AppendLine($"Windows PowerShell: {EngineLine}")
            .AppendLine(L.F("Pantalla: {0}", DisplayLine))
            .AppendLine(L.F("Registros: {0}", AppLog.LogFolder))
            .ToString();
        try
        {
            Clipboard.SetText(text);
            CopyButton.Content = L.T("Copiado");
        }
        catch (Exception ex)
        {
            // El portapapeles puede estar ocupado por otra aplicación.
            AppLog.Warn($"No se pudo copiar el diagnóstico: {ex.Message}");
            CopyButton.Content = L.T("Inténtalo de nuevo");
        }
    }

    private void OpenLogs_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppLog.LogFolder}\"") { UseShellExecute = true });
}
