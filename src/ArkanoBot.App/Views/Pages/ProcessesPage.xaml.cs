using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed class ProcessItem
{
    public int Pid { get; init; }
    public string Name { get; init; } = string.Empty;
    public double MemoryMB { get; init; }
    public double Cpu { get; init; }
    public string Window { get; init; } = string.Empty;
    public string MemoryText => MemoryMB.ToString("N1");
    public string CpuText => Cpu.ToString("N1");
}

public sealed partial class ProcessesPage : Page
{
    private List<ProcessItem> _all = [];

    public ProcessesPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => UpdateButtons();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        LoadingRing.IsActive = true;
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoProcessList",
                new Dictionary<string, object> { ["SortBy"] = "Memory" });
            _all = output.Select(o => new ProcessItem
            {
                Pid = o.Int("PID"),
                Name = o.Str("Nombre"),
                MemoryMB = o.Double("Memoria (MB)"),
                Cpu = o.Double("CPU (s)"),
                Window = o.Str("Ventana"),
            }).ToList();
            ApplyView();
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude leer los procesos"), ex.Message);
        }
        finally
        {
            LoadingRing.IsActive = false;
        }
    }

    private void ApplyView()
    {
        var filter = FilterBox.Text.Trim();
        IEnumerable<ProcessItem> view = _all;
        if (filter.Length > 0)
        {
            view = view.Where(p => p.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
                                   || p.Window.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
                                   || p.Pid.ToString() == filter);
        }
        view = SortCombo.SelectedIndex switch
        {
            1 => view.OrderByDescending(p => p.Cpu),
            2 => view.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase),
            _ => view.OrderByDescending(p => p.MemoryMB),
        };
        var list = view.ToList();
        ProcessList.ItemsSource = list;
        CountText.Text = L.F("{0} de {1} procesos", list.Count, _all.Count);
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var enabled = ProcessList.SelectedItem is ProcessItem && !Operation.IsBusy;
        KillButton.IsEnabled = enabled;
        KillTreeButton.IsEnabled = enabled;
    }

    private void Filter_TextChanged(object sender, TextChangedEventArgs e) => ApplyView();

    private void Sort_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProcessList is not null)
        {
            ApplyView();
        }
    }

    private void ProcessList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private void Kill_Click(object sender, RoutedEventArgs e) => _ = KillAsync(false);

    private void KillTree_Click(object sender, RoutedEventArgs e) => _ = KillAsync(true);

    private async Task KillAsync(bool tree)
    {
        if (ProcessList.SelectedItem is not ProcessItem p)
        {
            return;
        }
        if (!await Dialogs.ConfirmAsync(XamlRoot, L.F("¿Terminar {0} (PID {1})?", p.Name, p.Pid),
                (tree ? L.T("También se terminarán todos sus procesos hijos. ") : string.Empty) + L.T("Se perderán los datos que no se hayan guardado."),
                L.T("Terminar")))
        {
            return;
        }
        var result = await Operation.RunAsync(L.F("Terminando {0}...", p.Name), "Stop-ArkanoProcess",
            new Dictionary<string, object> { ["Target"] = p.Pid.ToString(), ["Tree"] = tree });
        if (result.Success)
        {
            await LoadAsync();
        }
    }
}
