using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed class RestorePointItem
{
    public int Number { get; init; }
    public string Description { get; init; } = string.Empty;
    public DateTime? Date { get; init; }
    public string Caption => $"N.º {Number}" + (Date is { } d ? $" · {d:dddd d 'de' MMMM 'de' yyyy, HH:mm}" : string.Empty);
}

public sealed partial class ProtectionPage : Page
{
    private const string StatusScript = """
        $s = Get-ArkanoSystemProtectionStatus
        [pscustomobject]@{ Kind = 'Status'; Drive = $s.Drive; Enabled = $s.Enabled; Policy = $s.DisabledByPolicy }
        foreach ($p in Get-ArkanoRestorePoints) {
            [pscustomobject]@{ Kind = 'Point'; Number = $p.Number; Description = $p.Description; Date = $p.Date }
        }
        """;

    private bool _loaded;
    private bool _enabled;

    public ProtectionPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
        Operation.RecentTag = "Protection";
        Operation.RecentCommands = new Dictionary<string, (string, string)>
        {
            ["Enable-ArkanoSystemProtection"] = (L.T("Activar la Protección del sistema"), "\uE8D7"),
            ["New-ArkanoRestorePoint"] = (L.T("Crear un punto de restauración"), "\uE7A7"),
            ["Start-ArkanoSystemRestoreUI"] = (L.T("Restaurar sistema"), "\uE777"),
        };
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (!_loaded)
        {
            _loaded = true;
            NameBox.Text = L.F("ARKANO: punto manual del {0:d}", DateTime.Now);
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(StatusScript);
            var status = output.FirstOrDefault(o => o.Str("Kind") == "Status");
            var points = output.Where(o => o.Str("Kind") == "Point")
                .Select(o => new RestorePointItem { Number = o.Int("Number"), Description = o.Str("Description"), Date = o.Date("Date") })
                .ToList();
            PointList.ItemsSource = points;
            NoPointsText.Visibility = points.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            var drive = status?.Str("Drive") ?? "C:";
            _enabled = status?.Bool("Enabled") == true;
            var policy = status?.Bool("Policy") == true;
            StatusTitle.Text = _enabled ? L.F("La Protección del sistema está activada en {0}", drive) : L.F("La Protección del sistema está desactivada en {0}", drive);
            StatusDetail.Text = policy
                ? L.T("Una directiva de grupo (DisableSR) la tiene deshabilitada: quita esa directiva primero.")
                : L.F("Puntos de restauración: {0}", points.Count) + (points.FirstOrDefault() is { } last ? L.F(" · Último: \"{0}\"", last.Description) : string.Empty);
            StatusIcon.Foreground = (Brush)Application.Current.Resources[_enabled ? "SystemFillColorSuccessBrush" : "SystemFillColorCautionBrush"];
            EnableButton.Content = _enabled ? L.T("Aplicar") : L.T("Activar");
            CreateButton.IsEnabled = _enabled;
        }
        catch (Exception ex)
        {
            StatusTitle.Text = L.T("No pude comprobar la Protección del sistema");
            StatusDetail.Text = ex.Message;
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void Enable_Click(object sender, RoutedEventArgs e)
    {
        var percent = double.IsNaN(MaxPercentBox.Value) ? 10 : (int)MaxPercentBox.Value;
        await Operation.RunAsync(L.T("Activando la Protección del sistema..."), "Enable-ArkanoSystemProtection",
            new Dictionary<string, object> { ["MaxPercent"] = Math.Clamp(percent, 1, 50) });
        await LoadAsync();
    }

    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            Operation.Show(InfoBarSeverity.Informational, L.T("Escribe un nombre"), L.T("El punto de restauración necesita un nombre para reconocerlo después."));
            return;
        }
        await Operation.RunAsync(L.T("Creando el punto de restauración (puede tardar uno o dos minutos)..."), "New-ArkanoRestorePoint",
            new Dictionary<string, object> { ["Description"] = name });
        await LoadAsync();
    }

    private async void OpenRestore_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Abriendo Restaurar sistema..."), "Start-ArkanoSystemRestoreUI");
}
