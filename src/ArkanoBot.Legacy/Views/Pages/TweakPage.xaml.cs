using System.ComponentModel;
using System.Management.Automation;
using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public partial class TweakPage : Page, IArkanoPage
{
    private const string DetailScript = """
        param([string]$Id)
        $t = Get-ArkanoTweak -Id $Id
        $tamper = $false
        if ((Get-ArkanoProperty $t 'precheck') -eq 'defender') {
            $d = Get-ArkanoDefenderStatus
            if ($d) { $tamper = [bool]$d.TamperProtection }
        }
        [pscustomobject]@{
            RowType     = 'Info'
            Description = (@($t.description) -join "`n")
            Tamper      = $tamper
            FollowUp    = [string](Get-ArkanoProperty $t 'followUp')
        }
        foreach ($f in Get-ArkanoTweakFileList -Tweak $t) {
            [pscustomobject]@{ RowType = 'File'; File = $f.File; Label = $f.Label; Optional = $f.Optional }
        }
        foreach ($e in Get-ArkanoTweakEntries -Id $Id) { $e | Add-Member -NotePropertyName RowType -NotePropertyValue 'Entry' -Force -PassThru }
        """;

    private const string TamperScript = """
        $d = Get-ArkanoDefenderStatus
        [bool]($d -and $d.TamperProtection)
        """;

    private readonly List<TweakFileGroup> _groups = [];
    private readonly List<TweakEntry> _entries = [];
    private readonly Dictionary<int, bool> _customSelection = [];
    private TweakItem? _tweak;
    private string _followUp = string.Empty;
    private bool _tamper;
    private bool _updating;
    private bool _customSelectionReady;

    public TweakPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
    }

    private bool IsCustom => CustomRadio.IsChecked == true;

    // La misma instancia puede mostrar varios ajustes: todo se reinicia antes de cargar el nuevo.
    private void Reset()
    {
        foreach (var entry in _entries)
        {
            entry.PropertyChanged -= Entry_PropertyChanged;
        }
        _groups.Clear();
        _entries.Clear();
        _customSelection.Clear();
        _customSelectionReady = false;
        _followUp = string.Empty;
        GroupList.ItemsSource = null;
        IncompatibleBar.IsOpen = false;
        RiskBar.IsOpen = false;
        TierBar.IsOpen = false;
        ErrorBar.IsOpen = false;
        SetTamper(false);
        Operation.HideResult();
        Actions.Visibility = Visibility.Collapsed;
        LoadingRing.Visibility = Visibility.Visible;
        _updating = true;
        FullRadio.IsChecked = true;
        _updating = false;
    }

    public async void OnNavigatedTo(object? parameter)
    {
        if (parameter is not TweakItem tweak || ReferenceEquals(tweak, _tweak) && _entries.Count > 0)
        {
            return;
        }
        Reset();
        _tweak = tweak;
        TitleText.Text = tweak.Name;
        DescriptionText.Text = tweak.Description;
        RiskIcon.Symbol = tweak.RiskSymbol;
        RiskIcon.Foreground = tweak.RiskBrush;
        RiskText.Text = tweak.RiskText;
        RestorePointCheck.IsChecked = tweak.Risk != "bajo";

        if (!tweak.Compatible)
        {
            IncompatibleBar.Message = tweak.IncompatibleReason;
            IncompatibleBar.IsOpen = true;
            LoadingRing.Visibility = Visibility.Collapsed;
            return;
        }
        switch (tweak.Risk)
        {
            case "alto":
                RiskBar.Severity = InfoBarSeverity.Error;
                RiskBar.Title = L.T("Riesgo alto");
                RiskBar.Message = L.T("Reduce la seguridad del sistema. Se creará una copia de seguridad para poder revertirlo y se te pedirá una confirmación adicional.");
                RiskBar.IsOpen = true;
                break;
            case "medio":
                RiskBar.Severity = InfoBarSeverity.Warning;
                RiskBar.Title = L.T("Riesgo medio");
                RiskBar.Message = L.T("Se creará una copia de seguridad para poder revertirlo desde \"Revertir ajustes aplicados\".");
                RiskBar.IsOpen = true;
                break;
        }
        if (tweak.NotRecommendedForTier)
        {
            TierBar.Message = L.F("Este ajuste no se recomienda en ArkanoidOS {0}.", tweak.Tier);
            TierBar.IsOpen = true;
        }

        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(DetailScript, new Dictionary<string, object> { ["Id"] = tweak.Id });
            if (!ReferenceEquals(tweak, _tweak))
            {
                return;   // se abrió otro ajuste mientras se cargaba este
            }
            Load(output);
            Actions.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void Load(IReadOnlyList<PSObject> output)
    {
        foreach (var o in output)
        {
            switch (o.Str("RowType"))
            {
                case "Info":
                    var description = o.Str("Description");
                    if (description.Length > 0)
                    {
                        DescriptionText.Text = description;
                    }
                    _followUp = o.Str("FollowUp");
                    SetTamper(o.Bool("Tamper"));
                    break;
                case "File":
                    _groups.Add(new TweakFileGroup { File = o.Str("File"), Label = L.Bot(o.Str("Label")), Optional = o.Bool("Optional") });
                    break;
                case "Entry":
                    var entry = TweakEntry.FromPSObject(o);
                    entry.PropertyChanged += Entry_PropertyChanged;
                    _entries.Add(entry);
                    var file = o.Str("File");
                    (_groups.FirstOrDefault(g => g.File == file) ?? AddGroup(o)).Entries.Add(entry);
                    break;
            }
        }
        GroupList.ItemsSource = _groups.ToList();
        ApplyMode();
    }

    private TweakFileGroup AddGroup(PSObject o)
    {
        var group = new TweakFileGroup { File = o.Str("File"), Label = L.Bot(o.Str("FileLabel")), Optional = o.Bool("Optional") };
        _groups.Add(group);
        return group;
    }

    private void SetTamper(bool tamper)
    {
        _tamper = tamper;
        TamperBar.IsOpen = tamper;
        TamperActions.Visibility = tamper ? Visibility.Visible : Visibility.Collapsed;
        ApplyButton.IsEnabled = !tamper;
    }

    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (!_updating && SelectionTools is not null)
        {
            ApplyMode();
        }
    }

    // "Aplicar todo": los interruptores muestran el archivo completo (sin los extras opcionales) y no se pueden
    // cambiar. "Personalizar": se recupera la selección del usuario (al principio, la recomendada).
    private void ApplyMode()
    {
        var custom = IsCustom;
        _updating = true;
        foreach (var entry in _entries)
        {
            if (custom)
            {
                entry.IsSelected = _customSelection.TryGetValue(entry.Index, out var on) ? on : entry.DefaultSelected;
            }
            else
            {
                if (_customSelectionReady)
                {
                    _customSelection[entry.Index] = entry.IsSelected;
                }
                entry.IsSelected = !entry.Optional;
            }
            entry.IsEditable = custom;
        }
        _updating = false;
        _customSelectionReady = custom;
        SelectionTools.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        UpdateSummary();
    }

    private void Entry_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TweakEntry.IsSelected) && !_updating)
        {
            UpdateSummary();
        }
    }

    private static string Entries(int n) => n == 1 ? L.T("1 entrada") : L.F("{0} entradas", n);

    private void UpdateSummary()
    {
        if (IsCustom)
        {
            var selected = _entries.Count(x => x.IsSelected);
            SummaryText.Text = L.F("Seleccionadas: {0} de {1}.", selected, _entries.Count);
            return;
        }
        var count = _entries.Count(x => !x.Optional);
        var files = string.Join(", ", _groups.Where(g => !g.Optional).Select(g => g.File));
        SummaryText.Text = (count == 1 ? L.F("Se aplicará 1 entrada de {0}.", files) : L.F("Se aplicarán {0} de {1}.", Entries(count), files))
            + (_groups.Any(g => g.Optional) ? L.T(" Los extras opcionales de ARKANO sólo se aplican si los activas en \"Personalizar\".") : string.Empty);
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e) => _entries.ForEach(x => x.IsSelected = true);

    private void SelectNone_Click(object sender, RoutedEventArgs e) => _entries.ForEach(x => x.IsSelected = false);

    private void SelectDefault_Click(object sender, RoutedEventArgs e) => _entries.ForEach(x => x.IsSelected = x.DefaultSelected);

    private void OpenDefender_Click(object sender, RoutedEventArgs e) => Dialogs.Open("windowsdefender://threatsettings");

    private async void Recheck_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(TamperScript);
            SetTamper(output.FirstOrDefault()?.BaseObject is true);
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo comprobar Defender", ex);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_tweak is null || _tamper)
        {
            return;
        }
        var selected = _entries.Where(x => x.IsSelected).Select(x => x.Index).ToArray();
        if (IsCustom && selected.Length == 0)
        {
            Operation.Show(InfoBarSeverity.Informational, L.T("No seleccionaste ninguna entrada"),
                L.T("Activa al menos una entrada o elige \"Omitir este ajuste\". No hice ningún cambio."));
            return;
        }

        if (_tweak.Risk == "alto")
        {
            if (!await Dialogs.TypeToConfirmAsync(L.T("Ajuste de riesgo alto"),
                    L.F("\"{0}\" reduce la seguridad del sistema. Podrás revertirlo desde \"Revertir ajustes aplicados\".", _tweak.Name),
                    L.T("CONFIRMAR"), L.T("Aplicar")))
            {
                return;
            }
        }
        else if (!await Dialogs.ConfirmAsync(L.F("¿Aplicar \"{0}\"?", _tweak.Name),
                     IsCustom ? (selected.Length == 1 ? L.T("Se aplicará la entrada seleccionada.") : L.F("Se aplicarán las {0} entradas seleccionadas.", selected.Length)) : L.T("Se aplicará el archivo .reg completo."),
                     L.T("Aplicar"), primaryIsDefault: true))
        {
            return;
        }

        if (RestorePointCheck.IsChecked == true)
        {
            var name = L.F("ARKANO: antes de {0}", _tweak.Name);
            var rp = await Operation.RunAsync(L.T("Creando un punto de restauración (puede tardar uno o dos minutos)..."),
                "New-ArkanoRestorePoint", new Dictionary<string, object> { ["Description"] = name.Length > 200 ? name.Substring(0, 200) : name });
            if (!rp.Success && !await Dialogs.ConfirmAsync(L.T("No se creó el punto de restauración"),
                    L.F("{0}\n\n¿Aplicar el ajuste de todos modos? (La copia de seguridad del Registro se crea igualmente.)", rp.Message),
                    L.T("Aplicar de todos modos")))
            {
                return;
            }
        }

        var parameters = new Dictionary<string, object> { ["Id"] = _tweak.Id, ["Mode"] = IsCustom ? "Custom" : "Full" };
        if (IsCustom)
        {
            parameters["SelectedIndex"] = selected;
        }
        var result = await Operation.RunAsync(L.F("Aplicando \"{0}\"...", _tweak.Name), "Invoke-ArkanoTweak", parameters);
        if (!result.Success)
        {
            return;
        }

        switch (_followUp)
        {
            case "startupManager" when await Dialogs.ConfirmAsync(L.T("Programas de inicio"),
                L.T("¿Quieres elegir ahora qué programas no deben iniciar con Windows?"), L.T("Elegir ahora"), L.T("Más tarde"), true):
                Shell.Navigate(typeof(StartupAppsPage));
                break;
            case "bloatRemoval" when OsInfo.Build >= 9200 && await Dialogs.ConfirmAsync(L.T("Apps preinstaladas"),
                L.T("¿Quieres revisar y desinstalar las apps preinstaladas no deseadas?"), L.T("Revisar ahora"), L.T("Más tarde")):
                Shell.Navigate(typeof(BloatAppsPage));
                break;
        }
    }
}
