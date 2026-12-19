using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class DashboardPage : Page
{
    public DashboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await LoadAsync(forceRefresh: false);
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync(forceRefresh: true);

    private async Task LoadAsync(bool forceRefresh)
    {
        ErrorBar.IsOpen = false;
        LoadingBar.Visibility = Visibility.Visible;
        RefreshButton.IsEnabled = false;
        try
        {
            Show(await SystemInfoService.GetAsync(forceRefresh));
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            LoadingBar.Visibility = Visibility.Collapsed;
            RefreshButton.IsEnabled = true;
        }
    }

    private void Show(SystemInfo info)
    {
        EditionText.Text = info.EditionLine;
        OsText.Text = info.OsLine;
        BuildText.Text = string.IsNullOrWhiteSpace(info.ComputerModel) ? info.BuildLine : $"{info.BuildLine} · {info.ComputerModel}";
        CpuText.Text = info.CpuLine;
        RamText.Text = info.RamLine;
        GpuText.Text = string.IsNullOrWhiteSpace(info.Graphics) ? "—" : info.Graphics.Replace(" | ", Environment.NewLine);
        DiskText.Text = info.DiskLine;
        DiskBar.Value = info.DiskUsedPercent;
        CollectedText.Text = $"Datos recopilados a las {info.CollectedAt.LocalDateTime:HH:mm}. Sólo se guardan en este equipo y se vuelven a recopilar cada hora.";
    }
}
