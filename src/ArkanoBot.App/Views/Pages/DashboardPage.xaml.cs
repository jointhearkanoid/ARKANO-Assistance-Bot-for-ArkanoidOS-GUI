using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

/// <summary>Elemento de "Usado recientemente" preparado para mostrarse.</summary>
public sealed class RecentItemView(RecentEntry entry)
{
    public RecentEntry Entry { get; } = entry;
    public string Title => L.Bot(Entry.Title);
    public string Glyph => Entry.Glyph;
    public string When => RecentService.Describe(Entry.When);
}

public sealed partial class DashboardPage : Page
{
    private readonly SystemMetrics _metrics = new();
    private DispatcherQueueTimer? _timer;

    public DashboardPage()
    {
        InitializeComponent();
        Unloaded += (_, _) => StopMetrics();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        StartMetrics();
        ShowRecent();
        RecentService.Changed += OnRecentChanged;
        await LoadAsync(forceRefresh: false);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        RecentService.Changed -= OnRecentChanged;
        StopMetrics();
    }

    // --- Rendimiento en vivo (cada 1,5 s mientras la página está visible) --------------------------
    private void StartMetrics()
    {
        _metrics.Update();
        _timer ??= DispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(1500);
        _timer.Tick -= OnTick;
        _timer.Tick += OnTick;
        _timer.Start();
        ShowMetrics();
    }

    private void StopMetrics() => _timer?.Stop();

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        _metrics.Update();
        ShowMetrics();
    }

    private void ShowMetrics()
    {
        CpuGauge.Value = _metrics.CpuPercent;
        CpuDetail.Text = L.F("{0} procesadores lógicos", Environment.ProcessorCount);
        RamGauge.Value = _metrics.MemoryPercent;
        RamDetail.Text = L.F("{0:0.0} GB de {1:0.0} GB", _metrics.MemoryUsedGB, _metrics.MemoryTotalGB);
        DiskGauge.Value = _metrics.DiskPercent;
        DiskTitle.Text = L.F("Disco del sistema ({0})", _metrics.SystemDrive);
        DiskDetail.Text = L.F("{0:0.0} GB libres de {1:0.0} GB", _metrics.DiskFreeGB, _metrics.DiskTotalGB);
    }

    // --- Usado recientemente ------------------------------------------------------------------------
    private void OnRecentChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(ShowRecent);

    private void ShowRecent()
    {
        var items = RecentService.Items.Select(r => new RecentItemView(r)).ToList();
        RecentList.ItemsSource = items;
        NoRecentText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearRecentButton.Visibility = items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Recent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RecentEntry entry })
        {
            ShellPage.Current?.OpenRecent(entry);
        }
    }

    private void ClearRecent_Click(object sender, RoutedEventArgs e) => RecentService.Clear();

    // --- Especificaciones ----------------------------------------------------------------------------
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
        CollectedText.Text = L.F("Datos recopilados a las {0:HH:mm}. Sólo se guardan en este equipo y se vuelven a recopilar cada hora; el rendimiento en vivo no se guarda.", info.CollectedAt.LocalDateTime);
    }
}
