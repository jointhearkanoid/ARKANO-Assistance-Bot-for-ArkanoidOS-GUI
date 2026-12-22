using System.Management.Automation;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

/// <summary>Unidad de disco (Get-ArkanoVolumes).</summary>
public sealed class VolumeItem
{
    public required string Letter { get; init; }
    public string Label { get; init; } = string.Empty;
    public string FileSystem { get; init; } = string.Empty;
    public double SizeGB { get; init; }
    public bool IsSystem { get; init; }
    public string Type { get; init; } = string.Empty;

    public string Display => $"{Letter} {(Label.Length > 0 ? Label + " " : string.Empty)}({FileSystem}, {SizeGB:0.#} GB{(IsSystem ? L.T(", sistema") : string.Empty)})";

    public static VolumeItem FromPSObject(PSObject o) => new()
    {
        Letter = o.Str("Letter"),
        Label = o.Str("Label"),
        FileSystem = o.Str("FileSystem"),
        SizeGB = o.Double("SizeGB"),
        IsSystem = o.Bool("IsSystem"),
        Type = L.Bot(o.Str("Type")),
    };
}

public sealed partial class ToolboxPage : Page
{
    private bool _loaded;

    public ToolboxPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
        Operation.RecentTag = "Toolbox";
        Operation.RecentCommands = new Dictionary<string, (string, string)>
        {
            ["Invoke-ArkanoChkdsk"] = ("CHKDSK", "\uEDA2"),
            ["Invoke-ArkanoSfc"] = ("SFC (System File Checker)", "\uE9F5"),
            ["Invoke-ArkanoDism"] = ("DISM", "\uE90F"),
            ["Start-ArkanoDiskpart"] = ("DISKPART", "\uE756"),
            ["Start-ArkanoCleanmgr"] = (L.T("Liberar espacio en disco"), "\uE74D"),
            ["Clear-ArkanoTempFiles"] = (L.T("Limpiar archivos temporales"), "\uE7C3"),
            ["Format-ArkanoDrive"] = (L.T("Formatear unidades"), "\uE88E"),
            ["Show-ArkanoIpConfig"] = (L.T("Conoce tu IP"), "\uE968"),
            ["Get-ArkanoPublicIp"] = (L.T("IP pública"), "\uE774"),
            ["Clear-ArkanoDnsCache"] = (L.T("Limpiar la caché del DNS"), "\uE895"),
            ["Test-ArkanoPing"] = (L.T("Ping de la red"), "\uE703"),
            ["Invoke-ArkanoWinSAT"] = (L.T("Benchmark del PC (WinSAT)"), "\uEC4A"),
            ["Start-ArkanoDriversCloud"] = (L.T("Controladores: DriversCloud"), "\uE7F8"),
            ["Start-ArkanoIntelDsa"] = (L.T("Controladores: Intel DSA"), "\uE950"),
        };
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (_loaded)
        {
            return;
        }
        _loaded = true;
        await LoadVolumesAsync();
    }

    private async Task LoadVolumesAsync()
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoVolumes");
            var volumes = output.Select(VolumeItem.FromPSObject).ToList();
            ChkdskDriveCombo.ItemsSource = volumes;
            ChkdskDriveCombo.SelectedItem = volumes.FirstOrDefault(v => v.IsSystem) ?? volumes.FirstOrDefault();
            var formattable = volumes.Where(v => !v.IsSystem).ToList();
            FormatDriveCombo.ItemsSource = formattable;
            FormatDriveCombo.PlaceholderText = formattable.Count == 0 ? L.T("No hay unidades que se puedan formatear") : L.T("Elige una unidad");
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude leer las unidades"), ex.Message);
        }
    }

    // --- Disco y archivos del sistema ---------------------------------------------------------
    private async void Chkdsk_Click(object sender, RoutedEventArgs e)
    {
        if (ChkdskDriveCombo.SelectedItem is not VolumeItem drive)
        {
            return;
        }
        var mode = ChkdskModeCombo.SelectedIndex switch { 1 => "Online", 2 => "Fix", _ => "ReadOnly" };
        if (mode == "Fix" && !await Dialogs.ConfirmAsync(XamlRoot, L.F("¿Reparar {0}?", drive.Letter),
                drive.IsSystem
                    ? L.T("Es la unidad del sistema: CHKDSK la reparará en el próximo reinicio y puede tardar bastante. No apagues el equipo mientras tanto.")
                    : L.T("La unidad se desmontará mientras se repara: cierra los archivos que tengas abiertos en ella."),
                L.T("Reparar")))
        {
            return;
        }
        await Operation.RunAsync(L.F("CHKDSK en {0}...", drive.Letter), "Invoke-ArkanoChkdsk",
            new Dictionary<string, object> { ["Drive"] = drive.Letter, ["Mode"] = mode }, showOutput: true);
    }

    private async void Sfc_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("SFC está analizando los archivos del sistema (entre 5 y 20 minutos)..."), "Invoke-ArkanoSfc", showOutput: true);

    private async void DismScan_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("DISM /ScanHealth en curso..."), "Invoke-ArkanoDism",
            new Dictionary<string, object> { ["Operation"] = "ScanHealth" }, showOutput: true);

    private async void DismRestore_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("DISM /RestoreHealth en curso (necesita Internet y puede tardar bastante)..."), "Invoke-ArkanoDism",
            new Dictionary<string, object> { ["Operation"] = "RestoreHealth" }, showOutput: true);

    private async void Diskpart_Click(object sender, RoutedEventArgs e)
    {
        if (await Dialogs.ConfirmAsync(XamlRoot, L.T("¿Abrir DISKPART?"),
                L.T("DISKPART puede borrar discos y particiones de forma irreversible. Úsalo sólo si sabes lo que haces."), L.T("Abrir")))
        {
            await Operation.RunAsync(L.T("Abriendo DISKPART..."), "Start-ArkanoDiskpart");
        }
    }

    private async void Cleanmgr_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Liberador de espacio en disco abierto. Ciérralo para continuar usando ARKANO."), "Start-ArkanoCleanmgr");

    private async void Temp_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Limpiando los archivos temporales..."), "Clear-ArkanoTempFiles",
            new Dictionary<string, object> { ["IncludeWindowsUpdateCache"] = WuCacheCheck.IsChecked == true }, showOutput: true);

    private async void Format_Click(object sender, RoutedEventArgs e)
    {
        if (FormatDriveCombo.SelectedItem is not VolumeItem drive)
        {
            Operation.Show(InfoBarSeverity.Informational, L.T("Elige una unidad"), L.T("Selecciona la unidad que quieres formatear."));
            return;
        }
        var fs = FormatFsCombo.SelectedItem as string ?? "NTFS";
        var letter = drive.Letter[..1].ToUpperInvariant();
        if (!await Dialogs.TypeToConfirmAsync(XamlRoot, L.F("¿Formatear {0}?", drive.Letter),
                L.F("Se BORRARÁN TODOS LOS DATOS de {0}. Esta acción no se puede deshacer.", drive.Display), letter, L.T("Formatear")))
        {
            return;
        }
        await Operation.RunAsync(L.F("Formateando {0} en {1}...", drive.Letter, fs), "Format-ArkanoDrive",
            new Dictionary<string, object>
            {
                ["Drive"] = drive.Letter,
                ["FileSystem"] = fs,
                ["Label"] = FormatLabelBox.Text.Trim(),
                ["Quick"] = FormatQuickCheck.IsChecked == true,
            }, showOutput: true);
        await LoadVolumesAsync();
    }

    // --- Red ---------------------------------------------------------------------------------
    private async void IpConfig_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Consultando la configuración de red..."), "Show-ArkanoIpConfig",
            new Dictionary<string, object> { ["All"] = IpAllCheck.IsChecked == true }, showOutput: true);

    private async void PublicIp_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Consultando tu IP pública..."), "Get-ArkanoPublicIp");

    private async void FlushDns_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Limpiando la caché del DNS..."), "Clear-ArkanoDnsCache");

    private async void Ping_Click(object sender, RoutedEventArgs e)
    {
        var host = PingHostBox.Text.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(host, @"^[A-Za-z0-9][A-Za-z0-9\.\-:]*$"))
        {
            Operation.Show(InfoBarSeverity.Warning, L.T("Dirección no válida"), L.T("Escribe un nombre de dominio (ej.: google.com) o una IP."));
            return;
        }
        await Operation.RunAsync(L.F("Haciendo ping a {0}...", host), "Test-ArkanoPing",
            new Dictionary<string, object> { ["HostName"] = host }, showOutput: true);
    }

    // --- Sistema ---------------------------------------------------------------------------------
    private void Processes_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(ProcessesPage));

    private void Office_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(OfficePage));

    private async void WinSat_Click(object sender, RoutedEventArgs e)
    {
        if (!await Dialogs.ConfirmAsync(XamlRoot, L.T("¿Ejecutar el benchmark?"),
                L.T("Tarda unos minutos. No uses el equipo mientras tanto para obtener resultados fiables."), L.T("Ejecutar"), primaryIsDefault: true))
        {
            return;
        }
        var result = await Operation.RunAsync(L.T("WinSAT está midiendo el rendimiento del equipo..."), "Invoke-ArkanoWinSAT", showOutput: true);
        if (result.Data is PSObject scores)
        {
            var lines = scores.Properties.Select(p => $"{L.Bot(p.Name)}: {p.Value}");
            Operation.Show(result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Warning, L.T("Resultados del benchmark"),
                result.Message + Environment.NewLine + string.Join(" · ", lines));
        }
    }

    // --- Controladores -----------------------------------------------------------------------------
    private async void DriversCloud_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Abriendo DriversCloud..."), "Start-ArkanoDriversCloud");

    private async void IntelDsa_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Instalando Intel Driver & Support Assistant..."), "Start-ArkanoIntelDsa", showOutput: true);
}
