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

    public string Display => $"{Letter} {(Label.Length > 0 ? Label + " " : string.Empty)}({FileSystem}, {SizeGB:0.#} GB{(IsSystem ? ", sistema" : string.Empty)})";

    public static VolumeItem FromPSObject(PSObject o) => new()
    {
        Letter = o.Str("Letter"),
        Label = o.Str("Label"),
        FileSystem = o.Str("FileSystem"),
        SizeGB = o.Double("SizeGB"),
        IsSystem = o.Bool("IsSystem"),
        Type = o.Str("Type"),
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
            ["Start-ArkanoCleanmgr"] = ("Liberar espacio en disco", "\uE74D"),
            ["Clear-ArkanoTempFiles"] = ("Limpiar archivos temporales", "\uE7C3"),
            ["Format-ArkanoDrive"] = ("Formatear unidades", "\uE88E"),
            ["Show-ArkanoIpConfig"] = ("Conoce tu IP", "\uE968"),
            ["Get-ArkanoPublicIp"] = ("IP pública", "\uE774"),
            ["Clear-ArkanoDnsCache"] = ("Limpiar la caché del DNS", "\uE895"),
            ["Test-ArkanoPing"] = ("Ping de la red", "\uE703"),
            ["Invoke-ArkanoWinSAT"] = ("Benchmark del PC (WinSAT)", "\uEC4A"),
            ["Start-ArkanoDriversCloud"] = ("Controladores: DriversCloud", "\uE7F8"),
            ["Start-ArkanoIntelDsa"] = ("Controladores: Intel DSA", "\uE950"),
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
            FormatDriveCombo.PlaceholderText = formattable.Count == 0 ? "No hay unidades que se puedan formatear" : "Elige una unidad";
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, "No pude leer las unidades", ex.Message);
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
        if (mode == "Fix" && !await Dialogs.ConfirmAsync(XamlRoot, $"¿Reparar {drive.Letter}?",
                drive.IsSystem
                    ? "Es la unidad del sistema: CHKDSK la reparará en el próximo reinicio y puede tardar bastante. No apagues el equipo mientras tanto."
                    : "La unidad se desmontará mientras se repara: cierra los archivos que tengas abiertos en ella.",
                "Reparar"))
        {
            return;
        }
        await Operation.RunAsync($"CHKDSK en {drive.Letter}...", "Invoke-ArkanoChkdsk",
            new Dictionary<string, object> { ["Drive"] = drive.Letter, ["Mode"] = mode }, showOutput: true);
    }

    private async void Sfc_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("SFC está analizando los archivos del sistema (entre 5 y 20 minutos)...", "Invoke-ArkanoSfc", showOutput: true);

    private async void DismScan_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("DISM /ScanHealth en curso...", "Invoke-ArkanoDism",
            new Dictionary<string, object> { ["Operation"] = "ScanHealth" }, showOutput: true);

    private async void DismRestore_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("DISM /RestoreHealth en curso (necesita Internet y puede tardar bastante)...", "Invoke-ArkanoDism",
            new Dictionary<string, object> { ["Operation"] = "RestoreHealth" }, showOutput: true);

    private async void Diskpart_Click(object sender, RoutedEventArgs e)
    {
        if (await Dialogs.ConfirmAsync(XamlRoot, "¿Abrir DISKPART?",
                "DISKPART puede borrar discos y particiones de forma irreversible. Úsalo sólo si sabes lo que haces.", "Abrir"))
        {
            await Operation.RunAsync("Abriendo DISKPART...", "Start-ArkanoDiskpart");
        }
    }

    private async void Cleanmgr_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Liberador de espacio en disco abierto. Ciérralo para continuar usando ARKANO.", "Start-ArkanoCleanmgr");

    private async void Temp_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Limpiando los archivos temporales...", "Clear-ArkanoTempFiles",
            new Dictionary<string, object> { ["IncludeWindowsUpdateCache"] = WuCacheCheck.IsChecked == true }, showOutput: true);

    private async void Format_Click(object sender, RoutedEventArgs e)
    {
        if (FormatDriveCombo.SelectedItem is not VolumeItem drive)
        {
            Operation.Show(InfoBarSeverity.Informational, "Elige una unidad", "Selecciona la unidad que quieres formatear.");
            return;
        }
        var fs = FormatFsCombo.SelectedItem as string ?? "NTFS";
        var letter = drive.Letter[..1].ToUpperInvariant();
        if (!await Dialogs.TypeToConfirmAsync(XamlRoot, $"¿Formatear {drive.Letter}?",
                $"Se BORRARÁN TODOS LOS DATOS de {drive.Display}. Esta acción no se puede deshacer.", letter, "Formatear"))
        {
            return;
        }
        await Operation.RunAsync($"Formateando {drive.Letter} en {fs}...", "Format-ArkanoDrive",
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
        await Operation.RunAsync("Consultando la configuración de red...", "Show-ArkanoIpConfig",
            new Dictionary<string, object> { ["All"] = IpAllCheck.IsChecked == true }, showOutput: true);

    private async void PublicIp_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Consultando tu IP pública...", "Get-ArkanoPublicIp");

    private async void FlushDns_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Limpiando la caché del DNS...", "Clear-ArkanoDnsCache");

    private async void Ping_Click(object sender, RoutedEventArgs e)
    {
        var host = PingHostBox.Text.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(host, @"^[A-Za-z0-9][A-Za-z0-9\.\-:]*$"))
        {
            Operation.Show(InfoBarSeverity.Warning, "Dirección no válida", "Escribe un nombre de dominio (ej.: google.com) o una IP.");
            return;
        }
        await Operation.RunAsync($"Haciendo ping a {host}...", "Test-ArkanoPing",
            new Dictionary<string, object> { ["HostName"] = host }, showOutput: true);
    }

    // --- Sistema ---------------------------------------------------------------------------------
    private void Processes_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(ProcessesPage));

    private void Office_Click(object sender, RoutedEventArgs e) => ShellPage.Current?.Navigate(typeof(OfficePage));

    private async void WinSat_Click(object sender, RoutedEventArgs e)
    {
        if (!await Dialogs.ConfirmAsync(XamlRoot, "¿Ejecutar el benchmark?",
                "Tarda unos minutos. No uses el equipo mientras tanto para obtener resultados fiables.", "Ejecutar", primaryIsDefault: true))
        {
            return;
        }
        var result = await Operation.RunAsync("WinSAT está midiendo el rendimiento del equipo...", "Invoke-ArkanoWinSAT", showOutput: true);
        if (result.Data is PSObject scores)
        {
            var lines = scores.Properties.Select(p => $"{p.Name}: {p.Value}");
            Operation.Show(result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Warning, "Resultados del benchmark",
                result.Message + Environment.NewLine + string.Join(" · ", lines));
        }
    }

    // --- Controladores -----------------------------------------------------------------------------
    private async void DriversCloud_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Abriendo DriversCloud...", "Start-ArkanoDriversCloud");

    private async void IntelDsa_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Instalando Intel Driver & Support Assistant...", "Start-ArkanoIntelDsa", showOutput: true);
}
