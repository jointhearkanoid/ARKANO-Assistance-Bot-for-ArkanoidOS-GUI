using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;

namespace ArkanoBot.Views.Pages;

public partial class BackupsPage : Page, IArkanoPage
{
    private const string BackupScript = """
        [pscustomobject]@{ Kind = 'Dir'; Path = (Get-ArkanoContext).BackupDir }
        Get-ArkanoRegBackup | Select-Object -First 100 | ForEach-Object {
            [pscustomobject]@{ Kind = 'Backup'; Path = $_.Path; Description = $_.Description; Date = $_.Date }
        }
        """;

    private string? _backupDir;

    public BackupsPage()
    {
        InitializeComponent();
    }

    public async void OnNavigatedTo(object? parameter) => await LoadAsync();

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private async Task LoadAsync()
    {
        LoadingRing.Visibility = Visibility.Visible;
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(BackupScript);
            _backupDir = output.FirstOrDefault(o => o.Str("Kind") == "Dir")?.Str("Path");
            var items = output.Where(o => o.Str("Kind") == "Backup")
                .Select(o => new BackupItem { Path = o.Str("Path"), Description = L.Bot(o.Str("Description")), Date = o.Date("Date") })
                .ToList();
            BackupList.ItemsSource = items;
            EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude leer las copias de seguridad"), ex.Message);
        }
        finally
        {
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: BackupItem backup })
        {
            return;
        }
        if (!await Dialogs.ConfirmAsync(L.T("¿Revertir este ajuste?"),
                L.F("Se restaurarán los valores del Registro guardados antes de aplicar \"{0}\" ({1}).", backup.Description, backup.DateText),
                L.T("Revertir"), primaryIsDefault: true))
        {
            return;
        }
        BackupList.IsEnabled = false;
        try
        {
            await Operation.RunAsync(L.F("Revirtiendo \"{0}\"...", backup.Description), "Restore-ArkanoRegBackup",
                new Dictionary<string, object> { ["Path"] = backup.Path });
        }
        finally
        {
            BackupList.IsEnabled = true;
        }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_backupDir is not null && Directory.Exists(_backupDir))
        {
            Dialogs.Open(_backupDir);
        }
    }
}
