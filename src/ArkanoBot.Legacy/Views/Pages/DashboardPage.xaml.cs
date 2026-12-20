using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ArkanoBot.Services;

namespace ArkanoBot.Views.Pages;

public partial class DashboardPage : Page
{
    private readonly SystemMetrics _metrics = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _loaded;

    public DashboardPage()
    {
        InitializeComponent();
        ErrorBar.IsOpen = false;
        _timer.Tick += (_, _) => UpdateMetrics();
        Loaded += async (_, _) =>
        {
            UpdateMetrics();
            _timer.Start();
            if (!_loaded)
            {
                _loaded = true;
                await LoadAsync();
            }
        };
        Unloaded += (_, _) => _timer.Stop();
    }

    private void UpdateMetrics()
    {
        _metrics.Update();
        CpuGauge.Value = _metrics.CpuPercent;
        CpuDetail.Text = $"{Environment.ProcessorCount} procesadores lógicos";
        RamGauge.Value = _metrics.MemoryPercent;
        RamDetail.Text = $"{_metrics.MemoryUsedGB:0.0} GB de {_metrics.MemoryTotalGB:0.0} GB";
        DiskGauge.Value = _metrics.DiskPercent;
        DiskTitle.Text = $"Disco del sistema ({_metrics.SystemDrive})";
        DiskDetail.Text = $"{_metrics.DiskFreeGB:0.0} GB libres de {_metrics.DiskTotalGB:0.0} GB";
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        ErrorBar.IsOpen = false;
        LoadingBar.Visibility = Visibility.Visible;
        RefreshButton.IsEnabled = false;
        EngineCard.Header = "Iniciando el motor…";
        EngineDetail.Text = $"Windows PowerShell {PowerShellRuntime.InstalledVersion ?? "no encontrado"}";
        try
        {
            await ArkanoBotService.Instance.InitializeAsync();
            EngineCard.Header = "Motor listo";
            EngineDetail.Text = $"Windows PowerShell {ArkanoBotService.Instance.EngineVersion} · módulos del bot cargados";

            var info = await SystemInfoService.GetAsync();
            EditionText.Text = info.EditionLine;
            OsText.Text = info.OsLine;
            BuildText.Text = info.BuildLine;
            CpuText.Text = info.CpuLine;
            RamText.Text = info.RamLine;
            GpuText.Text = string.IsNullOrWhiteSpace(info.Graphics) ? "—" : info.Graphics.Replace(" | ", "\n");
            DiskText.Text = info.DiskLine;
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudieron cargar los datos del equipo", ex);
            if (!ArkanoBotService.Instance.IsReady)
            {
                EngineCard.Header = "El motor no pudo iniciar";
            }
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
            OsText.Text = OsInfo.Summary;
        }
        finally
        {
            LoadingBar.Visibility = Visibility.Collapsed;
            RefreshButton.IsEnabled = true;
        }
    }
}
