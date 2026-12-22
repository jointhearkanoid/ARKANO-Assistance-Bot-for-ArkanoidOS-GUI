using System.Text.RegularExpressions;
using ArkanoBot.Models;
using ArkanoBot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class OfficeLicense : ObservableObject
{
    public required string Name { get; init; }
    public string Status { get; init; } = string.Empty;
    public required string Last5 { get; init; }
    public string Caption => $"...-{Last5} · {Status}";

    [ObservableProperty]
    public partial bool RemoveFirst { get; set; }
}

public sealed partial class OfficePage : Page
{
    private static readonly Regex KeyPattern = new(@"^[A-Z0-9]{5}(-[A-Z0-9]{5}){4}$");

    private List<OfficeLicense> _licenses = [];

    public OfficePage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
        Operation.RecentTag = "Toolbox";
        Operation.RecentCommands = new Dictionary<string, (string, string)>
        {
            ["Invoke-ArkanoOfficeActivation"] = (L.T("Activar Office"), "\uE8A5"),
        };
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        try
        {
            var info = (await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoOfficeInfo")).FirstOrDefault();
            var products = info?.Str("ClickToRunProducts") ?? string.Empty;
            ProductsText.Text = products.Length > 0 ? L.F("Productos detectados: {0}", products) : string.Empty;
            M365Bar.IsOpen = Regex.IsMatch(products, "O365|M365", RegexOptions.IgnoreCase);
            if (info is null || !info.Bool("Installed"))
            {
                ShowNotInstalled(L.T("No encontré Microsoft Office instalado en este equipo."));
                return;
            }
            if (info.Str("OsppPath").Length == 0)
            {
                ShowNotInstalled(L.T("Office está instalado, pero no encontré OSPP.VBS (la herramienta de licencias de Office)."));
                return;
            }
            Actions.Visibility = Visibility.Visible;
            await LoadLicensesAsync();
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude comprobar Office"), ex.Message);
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowNotInstalled(string message)
    {
        NotInstalledBar.Message = message;
        NotInstalledBar.IsOpen = true;
    }

    private async Task LoadLicensesAsync()
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoOfficeLicenses");
            _licenses = output.Select(o => new OfficeLicense { Name = o.Str("Name"), Status = o.Str("Status"), Last5 = o.Str("Last5") }).ToList();
        }
        catch (Exception ex)
        {
            _licenses = [];
            AppLog.Error("No se pudieron leer las licencias de Office", ex);
        }
        LicenseList.ItemsSource = _licenses;
        RemoveList.ItemsSource = _licenses;
        NoLicensesText.Visibility = _licenses.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RemovePanel.Visibility = _licenses.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Kms_Toggled(object sender, RoutedEventArgs e) =>
        KmsFields.Visibility = KmsToggle.IsOn ? Visibility.Visible : Visibility.Collapsed;

    private void Account_Click(object sender, RoutedEventArgs e) => Dialogs.Open("https://account.microsoft.com/services");

    private async void Status_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Consultando el estado de las licencias de Office..."), "Get-ArkanoOfficeLicenseStatus", showOutput: true);

    private async void RemoveKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: OfficeLicense license })
        {
            return;
        }
        if (!await Dialogs.ConfirmAsync(XamlRoot, L.T("¿Desinstalar esta clave?"),
                L.F("{0} (...-{1}). Office quedará sin activar hasta que registres otra clave.", license.Name, license.Last5), L.T("Desinstalar")))
        {
            return;
        }
        var result = await Operation.RunAsync(L.F("Desinstalando la clave ...-{0} (/unpkey)...", license.Last5), "Remove-ArkanoOfficeKey",
            new Dictionary<string, object> { ["Last5"] = license.Last5 });
        if (result.Success)
        {
            await LoadLicensesAsync();
        }
    }

    private async void RemoveKms_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Quitando el servidor KMS configurado (/remhst)..."), "Remove-ArkanoOfficeKmsHost");

    private async void Activate_Click(object sender, RoutedEventArgs e)
    {
        var key = KeyBox.Text.Trim().ToUpperInvariant();
        if (!KeyPattern.IsMatch(key))
        {
            Operation.Show(InfoBarSeverity.Warning, L.T("Clave no válida"), L.T("La clave debe tener el formato XXXXX-XXXXX-XXXXX-XXXXX-XXXXX."));
            return;
        }
        var kmsHost = KmsToggle.IsOn ? KmsHostBox.Text.Trim() : string.Empty;
        if (KmsToggle.IsOn && !Regex.IsMatch(kmsHost, @"^[A-Za-z0-9][A-Za-z0-9\.\-]*$"))
        {
            Operation.Show(InfoBarSeverity.Warning, L.T("Servidor KMS no válido"), L.T("Escribe el nombre DNS o la IP del servidor KMS de tu organización, o desactiva el módulo KMS."));
            return;
        }
        var port = double.IsNaN(KmsPortBox.Value) ? 1688 : (int)KmsPortBox.Value;
        var remove = _licenses.Where(l => l.RemoveFirst).Select(l => l.Last5).ToArray();

        var summary = new List<string>();
        if (remove.Length > 0)
        {
            summary.Add(L.T("• Desinstalar claves: ") + string.Join(", ", remove.Select(r => "...-" + r)));
        }
        summary.Add(L.F("• Registrar la clave {0}-XXXXX-XXXXX-XXXXX-{1}", key[..5], key[24..]));
        if (kmsHost.Length > 0)
        {
            summary.Add(L.F("• Servidor KMS: {0}:{1}", kmsHost, port));
        }
        summary.Add(L.T("• Activar Office (/act)"));
        if (!await Dialogs.ConfirmAsync(XamlRoot, L.T("Resumen de la activación"), string.Join("\n", summary), L.T("Activar"), primaryIsDefault: true))
        {
            return;
        }

        var parameters = new Dictionary<string, object> { ["ProductKey"] = key, ["RemoveKeys"] = remove };
        if (kmsHost.Length > 0)
        {
            parameters["KmsHost"] = kmsHost;
            parameters["KmsPort"] = port;
        }
        var result = await Operation.RunAsync(L.T("Activando Office..."), "Invoke-ArkanoOfficeActivation", parameters, showOutput: true);
        KeyBox.Text = string.Empty;
        if (result.Success || remove.Length > 0)
        {
            await LoadLicensesAsync();
        }
    }
}
