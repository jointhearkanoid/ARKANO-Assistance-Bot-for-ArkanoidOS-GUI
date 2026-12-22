using System.Globalization;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Win32;
using Windows.UI;

namespace ArkanoBot.Views.Pages;

/// <summary>Color de la paleta de ArkanoidOS.</summary>
public sealed class AccentPreset
{
    public required string Name { get; init; }
    public required string Hex { get; init; }
    public string Label => $"{Name} ({Hex})";
    public Brush Brush => new SolidColorBrush(PersonalizationPage.ParseHex(Hex));
}

/// <summary>Archivo incluido con el bot (tema o skin).</summary>
public sealed class FileChoice
{
    public required string Name { get; init; }
    public required string Path { get; init; }
}

public sealed partial class PersonalizationPage : Page
{
    private const string DataScript = """
        $p = Get-ArkanoAccentPresets
        foreach ($k in $p.Keys) { [pscustomobject]@{ Kind = 'Accent'; Name = $k; Value = $p[$k] } }
        foreach ($t in Get-ArkanoThemePacks) { [pscustomobject]@{ Kind = 'Theme'; Name = $t.Name; Value = $t.Path } }
        [pscustomobject]@{ Kind = 'Rainmeter'; Name = 'Rainmeter'; Value = [string](Get-ArkanoRainmeterPath) }
        foreach ($s in Get-ArkanoRainmeterSkins) { [pscustomobject]@{ Kind = 'Skin'; Name = $s.Name; Value = $s.Path } }
        """;

    // Si System.Drawing no está disponible, se leen los nombres del Registro de fuentes.
    private const string FontsScript = """
        $f = @(Get-ArkanoInstalledFonts)
        if ($f.Count -eq 0) {
            $f = (Get-Item 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts').GetValueNames() |
                ForEach-Object { $_ -replace '\s*\((TrueType|OpenType)\)$', '' } |
                Where-Object { $_ -and $_ -notmatch '&' } | Sort-Object -Unique
        }
        $f
        """;

    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private bool _loaded;
    private bool _suppressEvents;
    private string _accentHex = "#0078D4";
    private List<string> _fonts = [];

    public PersonalizationPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
        Operation.RecentTag = "Personalization";
        Operation.RecentCommands = new Dictionary<string, (string, string)>
        {
            ["Set-ArkanoThemeMode"] = (L.T("Modo de color"), "\uE790"),
            ["Set-ArkanoTransparency"] = (L.T("Efectos de transparencia"), "\uF5EF"),
            ["Set-ArkanoAccentColor"] = (L.T("Color de énfasis"), "\uE771"),
            ["Install-ArkanoThemePack"] = (L.T("Temas de ArkanoidOS"), "\uE91B"),
            ["Disable-ArkanoStartSuggestions"] = (L.T("Sugerencias en Inicio"), "\uE8BC"),
            ["Set-ArkanoTaskbarAlignment"] = (L.T("Alineación de la barra de tareas"), "\uE90E"),
            ["Set-ArkanoSystemFont"] = (L.T("Fuente del sistema"), "\uE8D2"),
            ["Install-ArkanoRainmeterSkin"] = (L.T("Skins de Rainmeter"), "\uE9D9"),
        };
    }

    internal static Color ParseHex(string hex)
    {
        var h = hex.Trim().TrimStart('#');
        if (h.Length != 6 || !uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
        {
            return Color.FromArgb(255, 0, 120, 212);
        }
        return Color.FromArgb(255, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    private static int? ReadUserDword(string key, string name) =>
        Registry.CurrentUser.OpenSubKey(key)?.GetValue(name) is int value ? value : null;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (_loaded)
        {
            return;
        }
        _loaded = true;
        ReadCurrentState();
        await LoadDataAsync();
    }

    private void ReadCurrentState()
    {
        _suppressEvents = true;
        ModeCombo.SelectedIndex = ReadUserDword(PersonalizeKey, "AppsUseLightTheme") == 1 ? 1 : 0;
        TransparencyToggle.IsOn = ReadUserDword(PersonalizeKey, "EnableTransparency") != 0;

        var build = Environment.OSVersion.Version.Build;
        if (build >= 22000)
        {
            TaskbarCombo.SelectedIndex = ReadUserDword(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl") == 0 ? 0 : 1;
        }
        else
        {
            TaskbarRow.Visibility = Visibility.Collapsed;
        }

        // Color de énfasis actual (AccentColor usa el orden ABGR).
        if (ReadUserDword(@"Software\Microsoft\Windows\DWM", "AccentColor") is int abgr)
        {
            var u = unchecked((uint)abgr);
            SetAccent($"#{u & 0xFF:X2}{(u >> 8) & 0xFF:X2}{(u >> 16) & 0xFF:X2}");
        }
        else
        {
            SetAccent(_accentHex);
        }
        AccentStartCheck.IsChecked = ReadUserDword(PersonalizeKey, "ColorPrevalence") == 1;
        _suppressEvents = false;
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(DataScript);
            AccentGrid.ItemsSource = output.Where(o => o.Str("Kind") == "Accent")
                .Select(o => new AccentPreset { Name = L.Bot(o.Str("Name")), Hex = o.Str("Value") }).ToList();

            var themes = output.Where(o => o.Str("Kind") == "Theme")
                .Select(o => new FileChoice { Name = L.Bot(o.Str("Name")), Path = o.Str("Value") }).ToList();
            ThemeList.ItemsSource = themes;
            NoThemesText.Visibility = themes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            var rainmeter = output.FirstOrDefault(o => o.Str("Kind") == "Rainmeter")?.Str("Value");
            var skins = output.Where(o => o.Str("Kind") == "Skin")
                .Select(o => new FileChoice { Name = L.Bot(o.Str("Name")), Path = o.Str("Value") }).ToList();
            if (string.IsNullOrEmpty(rainmeter))
            {
                RainmeterRow.Description = L.T("Rainmeter no está instalado. Instálalo primero desde la sección Programas.");
                RainmeterButton.IsEnabled = false;
            }
            else
            {
                RainmeterRow.Description = skins.Count > 0
                    ? L.F("Rainmeter está instalado en {0}. Instala uno de los skins incluidos o un archivo .rmskin propio.", rainmeter)
                    : L.F("Rainmeter está instalado en {0}. Elige un archivo .rmskin para instalarlo.", rainmeter);
                RainmeterButton.IsEnabled = true;
                SkinList.ItemsSource = skins;
            }
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, L.T("No pude cargar las opciones de personalización"), ex.Message);
        }

        try
        {
            var fonts = await ArkanoBotService.Instance.InvokeScriptAsync(FontsScript);
            _fonts = fonts.Select(f => f.ToString()).Where(f => f.Length > 0).Distinct().ToList();
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudieron leer las fuentes instaladas", ex);
        }
    }

    // --- Modo y transparencia ---------------------------------------------------------
    private async void ApplyMode_Click(object sender, RoutedEventArgs e)
    {
        var mode = ModeCombo.SelectedIndex == 1 ? "Light" : "Dark";
        var scope = ScopeCombo.SelectedIndex switch { 1 => "Apps", 2 => "System", _ => "Both" };
        await Operation.RunAsync(mode == "Light" ? L.T("Activando el modo claro...") : L.T("Activando el modo oscuro..."),
            "Set-ArkanoThemeMode", new Dictionary<string, object> { ["Mode"] = mode, ["Scope"] = scope });
    }

    private async void Transparency_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
        {
            return;
        }
        await Operation.RunAsync(L.T("Cambiando los efectos de transparencia..."), "Set-ArkanoTransparency",
            new Dictionary<string, object> { ["Enabled"] = TransparencyToggle.IsOn });
    }

    // --- Color de énfasis ---------------------------------------------------------------
    private void SetAccent(string hex)
    {
        _accentHex = hex.ToUpperInvariant();
        var color = ParseHex(_accentHex);
        AccentPreview.Background = new SolidColorBrush(color);
        AccentHexText.Text = _accentHex;
        CustomColorPicker.Color = color;
    }

    private void AccentGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AccentGrid.SelectedItem is AccentPreset preset)
        {
            SetAccent(preset.Hex);
        }
    }

    private void UseCustomColor_Click(object sender, RoutedEventArgs e)
    {
        var c = CustomColorPicker.Color;
        AccentGrid.SelectedItem = null;
        SetAccent($"#{c.R:X2}{c.G:X2}{c.B:X2}");
        ColorFlyout.Hide();
    }

    private async void ApplyAccent_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.F("Aplicando el color de énfasis {0}...", _accentHex), "Set-ArkanoAccentColor",
            new Dictionary<string, object>
            {
                ["Hex"] = _accentHex,
                ["ShowOnStartAndTaskbar"] = AccentStartCheck.IsChecked == true,
                ["ShowOnTitleBars"] = AccentTitleCheck.IsChecked == true,
            });

    // --- Temas, Inicio y barra de tareas ------------------------------------------------
    private async void ApplyTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FileChoice theme })
        {
            await Operation.RunAsync(L.F("Aplicando el tema {0}...", theme.Name), "Install-ArkanoThemePack",
                new Dictionary<string, object> { ["Path"] = theme.Path });
        }
    }

    private async void DisableSuggestions_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Desactivando las sugerencias en Inicio..."), "Disable-ArkanoStartSuggestions");

    private async void Taskbar_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents || TaskbarCombo.SelectedIndex < 0)
        {
            return;
        }
        await Operation.RunAsync(L.T("Cambiando la alineación de la barra de tareas..."), "Set-ArkanoTaskbarAlignment",
            new Dictionary<string, object> { ["Alignment"] = TaskbarCombo.SelectedIndex == 0 ? "Left" : "Center" });
    }

    // --- Fuente del sistema ---------------------------------------------------------------
    private void FontBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        var query = sender.Text.Trim();
        UpdateFontPreview(query);
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
        {
            return;
        }
        sender.ItemsSource = query.Length == 0
            ? null
            : _fonts.Where(f => f.Contains(query, StringComparison.CurrentCultureIgnoreCase)).Take(12).ToList();
    }

    private void FontBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        sender.Text = args.SelectedItem?.ToString() ?? string.Empty;
        UpdateFontPreview(sender.Text);
    }

    private void UpdateFontPreview(string font)
    {
        try
        {
            FontPreview.FontFamily = new FontFamily(font.Length == 0 ? "Segoe UI" : font);
        }
        catch
        {
            FontPreview.FontFamily = new FontFamily("Segoe UI");
        }
    }

    private async void ApplyFont_Click(object sender, RoutedEventArgs e)
    {
        var font = FontBox.Text.Trim();
        if (font.Length == 0)
        {
            Operation.Show(InfoBarSeverity.Informational, L.T("Elige una fuente"), L.T("Escribe el nombre de una fuente instalada y elígela de la lista."));
            return;
        }
        if (!await Dialogs.ConfirmAsync(XamlRoot, L.F("¿Usar {0} como fuente del sistema?", font),
                L.T("Se crea una copia de seguridad del Registro y podrás volver a Segoe UI con \"Restaurar Segoe UI\". El cambio se ve al cerrar sesión o reiniciar."),
                L.T("Aplicar")))
        {
            return;
        }
        await Operation.RunAsync(L.F("Cambiando la fuente del sistema a {0}...", font), "Set-ArkanoSystemFont",
            new Dictionary<string, object> { ["FontName"] = font });
    }

    private async void RestoreFont_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync(L.T("Restaurando la fuente Segoe UI..."), "Set-ArkanoSystemFont",
            new Dictionary<string, object> { ["RestoreDefault"] = true });

    // --- Rainmeter ---------------------------------------------------------------------------
    private async void InstallSkin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FileChoice skin })
        {
            await InstallSkinAsync(skin.Path);
        }
    }

    private async void InstallSkinFile_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindow is null)
        {
            return;
        }
        // El selector del Windows App SDK funciona aunque la app se ejecute como administrador.
        var picker = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(App.MainWindow.AppWindow.Id);
        picker.FileTypeFilter.Add(".rmskin");
        var file = await picker.PickSingleFileAsync();
        if (file is not null)
        {
            await InstallSkinAsync(file.Path);
        }
    }

    private Task<BotResult> InstallSkinAsync(string path) =>
        Operation.RunAsync(L.T("Abriendo el instalador de skins de Rainmeter..."), "Install-ArkanoRainmeterSkin",
            new Dictionary<string, object> { ["Path"] = path });
}
