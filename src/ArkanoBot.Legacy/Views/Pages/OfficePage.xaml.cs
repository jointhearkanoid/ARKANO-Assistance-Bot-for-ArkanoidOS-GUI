using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;

namespace ArkanoBot.Views.Pages;

public sealed class OfficeLicense : ObservableObject
{
    private bool _removeFirst;

    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Last5 { get; set; } = string.Empty;
    public string Caption => $"...-{Last5} · {Status}";

    public bool RemoveFirst
    {
        get => _removeFirst;
        set => SetProperty(ref _removeFirst, value);
    }
}

public partial class OfficePage : Page, IArkanoPage
{
    private static readonly Regex KeyPattern = new(@"^[A-Z0-9]{5}(-[A-Z0-9]{5}){4}$");

    private List<OfficeLicense> _licenses = [];
    private bool _loaded;

    public OfficePage()
    {
        InitializeComponent();
        NotInstalledBar.IsOpen = false;
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    public async void OnNavigatedTo(object? parameter)
    {
        if (_loaded)
        {
            return;
        }
        _loaded = true;
        try
        {
            var info = (await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoOfficeInfo")).FirstOrDefault();
            var products = info?.Str("ClickToRunProducts") ?? string.Empty;
            ProductsText.Text = products.Length > 0 ? L.F("Productos detectados: {0}", products) : string.Empty;
            M365Panel.Visibility = Regex.IsMatch(products, "O365|M365", RegexOptions.IgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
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
        KmsFields.Visibility = KmsToggle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

    private void Account_Click(object sender, RoutedEventArgs e) => Dialogs.Open("https://account.microsoft.com/services");

    private async void Status_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Consultando el estado de las licencias de Office..."), "Get-ArkanoOfficeLicenseStatus", showOutput: true);

    private async void RemoveKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: OfficeLicense license })
        {
            return;
        }
        if (!await Dialogs.ConfirmAsync(L.T("¿Desinstalar esta clave?"),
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
        var useKms = KmsToggle.IsChecked == true;
        var kmsHost = useKms ? KmsHostBox.Text.Trim() : string.Empty;
        if (useKms && !Regex.IsMatch(kmsHost, @"^[A-Za-z0-9][A-Za-z0-9\.\-]*$"))
        {
            Operation.Show(InfoBarSeverity.Warning, L.T("Servidor KMS no válido"), L.T("Escribe el nombre DNS o la IP del servidor KMS de tu organización, o desactiva el módulo KMS."));
            return;
        }
        var port = KmsPortBox.Value is double v && !double.IsNaN(v) ? (int)v : 1688;
        var remove = _licenses.Where(l => l.RemoveFirst).Select(l => l.Last5).ToArray();

        var summary = new List<string>();
        if (remove.Length > 0)
        {
            summary.Add(L.T("• Desinstalar claves: ") + string.Join(", ", remove.Select(r => "...-" + r)));
        }
        summary.Add(L.F("• Registrar la clave {0}-XXXXX-XXXXX-XXXXX-{1}", key.Substring(0, 5), key.Substring(24)));
        if (kmsHost.Length > 0)
        {
            summary.Add(L.F("• Servidor KMS: {0}:{1}", kmsHost, port));
        }
        summary.Add(L.T("• Activar Office (/act)"));
        if (!await Dialogs.ConfirmAsync(L.T("Resumen de la activación"), string.Join("\n", summary), L.T("Activar"), primaryIsDefault: true))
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
