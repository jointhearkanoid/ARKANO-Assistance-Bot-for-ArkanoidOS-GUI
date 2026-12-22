using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public partial class BloatAppsPage : Page, IArkanoPage
{
    private readonly ObservableCollection<BloatItem> _items = [];

    public BloatAppsPage()
    {
        InitializeComponent();
        AppList.ItemsSource = _items;
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
    }

    public async void OnNavigatedTo(object? parameter) => await LoadAsync();

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private async Task LoadAsync()
    {
        LoadingRing.Visibility = Visibility.Visible;
        _items.Clear();
        try
        {
            var output = await ArkanoBotService.Instance.InvokeAsync("Get-ArkanoBloatApps");
            foreach (var o in output)
            {
                _items.Add(new BloatItem { Source = o, Name = o.Str("Name"), FullName = o.Str("PackageFullName") });
            }
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude buscar las apps preinstaladas"), ex.Message);
        }
        finally
        {
            LoadingRing.Visibility = Visibility.Collapsed;
            EmptyText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Toolbar.Visibility = _items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) { i.IsSelected = true; }
    }

    private void SelectNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) { i.IsSelected = false; }
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        var selected = _items.Where(i => i.IsSelected).ToList();
        if (selected.Count == 0)
        {
            Operation.Show(InfoBarSeverity.Informational, L.T("No seleccionaste ninguna app"), L.T("Marca las apps que quieres desinstalar."));
            return;
        }
        if (!await Dialogs.ConfirmAsync(selected.Count == 1 ? L.T("¿Desinstalar 1 app?") : L.F("¿Desinstalar {0} apps?", selected.Count),
                string.Join("\n", selected.Select(s => "• " + s.Name)), L.T("Desinstalar")))
        {
            return;
        }
        var result = await Operation.RunAsync(L.T("Desinstalando las apps seleccionadas..."), "Remove-ArkanoBloatApps",
            new Dictionary<string, object> { ["Packages"] = selected.Select(s => (object)s.Source!).ToArray() }, showOutput: true);
        if (result.Success || result.Message.Length > 0)
        {
            await LoadAsync();
        }
    }
}
