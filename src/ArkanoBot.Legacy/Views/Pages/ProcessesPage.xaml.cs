using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public sealed class ProcessItem
{
    public int Pid { get; set; }
    public string Name { get; set; } = string.Empty;
    public double MemoryMB { get; set; }
    public double Cpu { get; set; }
    public string Window { get; set; } = string.Empty;
    public string MemoryText => MemoryMB.ToString("N1");
    public string CpuText => Cpu.ToString("N1");
}

public partial class ProcessesPage : Page, IArkanoPage
{
    private List<ProcessItem> _all = [];

    public ProcessesPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => UpdateButtons();
    }

    public async void OnNavigatedTo(object? parameter) => await LoadAsync();

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private async Task LoadAsync()
    {
        LoadingRing.Visibility = Visibility.Visible;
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
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private static bool ContainsText(string source, string value) =>
        CultureInfo.CurrentCulture.CompareInfo.IndexOf(source, value, CompareOptions.IgnoreCase) >= 0;

    private void ApplyView()
    {
        var filter = FilterBox.Text.Trim();
        IEnumerable<ProcessItem> view = _all;
        if (filter.Length > 0)
        {
            view = view.Where(p => ContainsText(p.Name, filter) || ContainsText(p.Window, filter)
                                   || p.Pid.ToString(CultureInfo.InvariantCulture) == filter);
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
        if (!await Dialogs.ConfirmAsync(L.F("¿Terminar {0} (PID {1})?", p.Name, p.Pid),
                (tree ? L.T("También se terminarán todos sus procesos hijos. ") : string.Empty) + L.T("Se perderán los datos que no se hayan guardado."),
                L.T("Terminar")))
        {
            return;
        }
        var result = await Operation.RunAsync(L.F("Terminando {0}...", p.Name), "Stop-ArkanoProcess",
            new Dictionary<string, object> { ["Target"] = p.Pid.ToString(CultureInfo.InvariantCulture), ["Tree"] = tree });
        if (result.Success)
        {
            await LoadAsync();
        }
    }
}
