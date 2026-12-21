using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.Win32;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;

namespace ArkanoBot.Views.Pages;

/// <summary>Color de la paleta de ArkanoidOS.</summary>
public sealed class AccentPreset
{
    public string Name { get; set; } = string.Empty;
    public string Hex { get; set; } = string.Empty;
    public string Label => $"{Name} ({Hex})";
    public Brush Brush => new SolidColorBrush(PersonalizationPage.ParseHex(Hex));
}

/// <summary>Archivo incluido con el bot (tema o skin).</summary>
public sealed class FileChoice
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public bool IsSupported { get; set; } = true;
    public string Description { get; set; } = string.Empty;
}

public partial class PersonalizationPage : Page, IArkanoPage
{
    private const string DataScript = """
        $p = Get-ArkanoAccentPresets
        foreach ($k in $p.Keys) { [pscustomobject]@{ Kind = 'Accent'; Name = $k; Value = $p[$k] } }
        foreach ($t in Get-ArkanoThemePacks) { [pscustomobject]@{ Kind = 'Theme'; Name = $t.Name; Value = $t.Path } }
        [pscustomobject]@{ Kind = 'Rainmeter'; Name = 'Rainmeter'; Value = [string](Get-ArkanoRainmeterPath) }
        foreach ($s in Get-ArkanoRainmeterSkins) { [pscustomobject]@{ Kind = 'Skin'; Name = $s.Name; Value = $s.Path } }
        """;

    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private bool _loaded;
    private bool _suppressEvents;
    private string _accentHex = "#0078D4";

    public PersonalizationPage()
    {
        InitializeComponent();
        Operation.BusyChanged += (_, _) => Actions.IsEnabled = !Operation.IsBusy;
        AdaptToWindowsVersion();
    }

    // Lo que no existe en esta versión de Windows no se ofrece (el bot también lo rechazaría).
    private void AdaptToWindowsVersion()
    {
        var build = OsInfo.Build;
        if (build < 14393)
        {
            ModeRow.Visibility = Visibility.Collapsed;          // modo oscuro: Windows 10 1607
        }
        if (build < 10240)
        {
            TransparencyRow.Visibility = Visibility.Collapsed;  // Acrylic/Mica: Windows 10
            StartGroup.Visibility = Visibility.Collapsed;       // sugerencias en Inicio: Windows 10
            AccentStartCheck.Visibility = Visibility.Collapsed;
            AccentTitleCheck.Visibility = Visibility.Collapsed;
            AccentDescription.Text = "Color de los bordes de las ventanas y de la barra de tareas. Elige uno de la paleta de ArkanoidOS o un color personalizado.";
        }
        if (build < 22000)
        {
            TaskbarRow.Visibility = Visibility.Collapsed;       // alineación: Windows 11
        }
    }

    internal static Color ParseHex(string hex)
    {
        var h = hex.Trim().TrimStart('#');
        if (h.Length != 6 || !uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
        {
            return Color.FromRgb(0, 120, 212);
        }
        return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    private static int? ReadUserDword(string key, string name)
    {
        using var sub = Registry.CurrentUser.OpenSubKey(key);
        return sub?.GetValue(name) is int value ? value : null;
    }

    public async void OnNavigatedTo(object? parameter)
    {
        if (_loaded)
        {
            return;
        }
        _loaded = true;
        ReadCurrentState();
        LoadFonts();
        await LoadDataAsync();
    }

    private void ReadCurrentState()
    {
        _suppressEvents = true;
        ModeCombo.SelectedIndex = ReadUserDword(PersonalizeKey, "AppsUseLightTheme") == 1 ? 1 : 0;
        TransparencyToggle.IsChecked = ReadUserDword(PersonalizeKey, "EnableTransparency") != 0;
        if (OsInfo.Build >= 22000)
        {
            TaskbarCombo.SelectedIndex = ReadUserDword(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl") == 0 ? 0 : 1;
        }

        // Color actual: AccentColor (ABGR) en Windows 10/11; ColorizationColor (ARGB) en Windows 7 y 8.1.
        if (ReadUserDword(@"Software\Microsoft\Windows\DWM", "AccentColor") is int abgr && OsInfo.Build >= 10240)
        {
            var u = unchecked((uint)abgr);
            SetAccent($"#{u & 0xFF:X2}{(u >> 8) & 0xFF:X2}{(u >> 16) & 0xFF:X2}");
        }
        else if (ReadUserDword(@"Software\Microsoft\Windows\DWM", "ColorizationColor") is int argb)
        {
            var u = unchecked((uint)argb);
            SetAccent($"#{(u >> 16) & 0xFF:X2}{(u >> 8) & 0xFF:X2}{u & 0xFF:X2}");
        }
        else
        {
            SetAccent(_accentHex);
        }
        AccentStartCheck.IsChecked = ReadUserDword(PersonalizeKey, "ColorPrevalence") == 1;
        _suppressEvents = false;
    }

    // Fuentes instaladas, leídas por WPF (no hace falta PowerShell ni System.Drawing).
    private void LoadFonts()
    {
        var language = System.Windows.Markup.XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.IetfLanguageTag);
        var names = Fonts.SystemFontFamilies
            .Select(f => f.FamilyNames.TryGetValue(language, out var local) ? local : f.Source)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        FontBox.OriginalItemsSource = names;
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var output = await ArkanoBotService.Instance.InvokeScriptAsync(DataScript);
            AccentGrid.ItemsSource = output.Where(o => o.Str("Kind") == "Accent")
                .Select(o => new AccentPreset { Name = o.Str("Name"), Hex = o.Str("Value") }).ToList();

            // Los .deskthemepack llegaron con Windows 8: en Windows 7 se muestran desactivados.
            var themes = output.Where(o => o.Str("Kind") == "Theme")
                .Select(o =>
                {
                    var path = o.Str("Value");
                    var supported = OsInfo.Build >= 9200 || !path.EndsWith(".deskthemepack", StringComparison.OrdinalIgnoreCase);
                    return new FileChoice
                    {
                        Name = o.Str("Name"),
                        Path = path,
                        IsSupported = supported,
                        Description = supported ? "Fondos de pantalla y colores del tema" : "Este formato de tema (.deskthemepack) necesita Windows 8 o posterior.",
                    };
                }).ToList();
            ThemeList.ItemsSource = themes;
            NoThemesText.Visibility = themes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            var rainmeter = output.FirstOrDefault(o => o.Str("Kind") == "Rainmeter")?.Str("Value");
            var skins = output.Where(o => o.Str("Kind") == "Skin")
                .Select(o => new FileChoice { Name = o.Str("Name"), Path = o.Str("Value") }).ToList();
            if (string.IsNullOrEmpty(rainmeter))
            {
                RainmeterRow.Description = "Rainmeter no está instalado. Instálalo primero desde la sección Programas.";
                RainmeterButton.IsEnabled = false;
            }
            else
            {
                RainmeterRow.Description = skins.Count > 0
                    ? $"Rainmeter está instalado en {rainmeter}. Instala uno de los skins incluidos o un archivo .rmskin propio."
                    : $"Rainmeter está instalado en {rainmeter}. Elige un archivo .rmskin para instalarlo.";
                RainmeterButton.IsEnabled = true;
                SkinList.ItemsSource = skins;
            }
        }
        catch (Exception ex)
        {
            Operation.Show(InfoBarSeverity.Error, "No pude cargar las opciones de personalización", ex.Message);
        }
    }

    // --- Modo y transparencia ---------------------------------------------------------
    private async void ApplyMode_Click(object sender, RoutedEventArgs e)
    {
        var mode = ModeCombo.SelectedIndex == 1 ? "Light" : "Dark";
        var scope = ScopeCombo.SelectedIndex switch { 1 => "Apps", 2 => "System", _ => "Both" };
        await Operation.RunAsync(mode == "Light" ? "Activando el modo claro..." : "Activando el modo oscuro...",
            "Set-ArkanoThemeMode", new Dictionary<string, object> { ["Mode"] = mode, ["Scope"] = scope });
    }

    private async void Transparency_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
        {
            return;
        }
        await Operation.RunAsync("Cambiando los efectos de transparencia...", "Set-ArkanoTransparency",
            new Dictionary<string, object> { ["Enabled"] = TransparencyToggle.IsChecked == true });
    }

    // --- Color de énfasis ---------------------------------------------------------------
    private void SetAccent(string hex)
    {
        _accentHex = hex.ToUpperInvariant();
        AccentPreview.Background = new SolidColorBrush(ParseHex(_accentHex));
        AccentHexBox.Text = _accentHex;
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
        var text = AccentHexBox.Text.Trim();
        if (!text.StartsWith("#", StringComparison.Ordinal))
        {
            text = "#" + text;
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(text, "^#[0-9A-Fa-f]{6}$"))
        {
            Operation.Show(InfoBarSeverity.Warning, "Color no válido", "Escribe el color en formato hexadecimal, por ejemplo #0226EE.");
            return;
        }
        AccentGrid.SelectedItem = null;
        SetAccent(text);
    }

    private async void ApplyAccent_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync($"Aplicando el color de énfasis {_accentHex}...", "Set-ArkanoAccentColor",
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
            await Operation.RunAsync($"Aplicando el tema {theme.Name}...", "Install-ArkanoThemePack",
                new Dictionary<string, object> { ["Path"] = theme.Path });
        }
    }

    private async void DisableSuggestions_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Desactivando las sugerencias en Inicio...", "Disable-ArkanoStartSuggestions");

    private async void Taskbar_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents || TaskbarCombo.SelectedIndex < 0 || OsInfo.Build < 22000)
        {
            return;
        }
        await Operation.RunAsync("Cambiando la alineación de la barra de tareas...", "Set-ArkanoTaskbarAlignment",
            new Dictionary<string, object> { ["Alignment"] = TaskbarCombo.SelectedIndex == 0 ? "Left" : "Center" });
    }

    // --- Fuente del sistema ---------------------------------------------------------------
    private void FontBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) =>
        UpdateFontPreview(sender.Text?.Trim() ?? string.Empty);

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
        var font = FontBox.Text?.Trim() ?? string.Empty;
        if (font.Length == 0)
        {
            Operation.Show(InfoBarSeverity.Informational, "Elige una fuente", "Escribe el nombre de una fuente instalada y elígela de la lista.");
            return;
        }
        if (!await Dialogs.ConfirmAsync($"¿Usar {font} como fuente del sistema?",
                "Se crea una copia de seguridad del Registro y podrás volver a Segoe UI con \"Restaurar Segoe UI\". El cambio se ve al cerrar sesión o reiniciar.",
                "Aplicar"))
        {
            return;
        }
        await Operation.RunAsync($"Cambiando la fuente del sistema a {font}...", "Set-ArkanoSystemFont",
            new Dictionary<string, object> { ["FontName"] = font });
    }

    private async void RestoreFont_Click(object sender, RoutedEventArgs e) =>
        await Operation.RunAsync("Restaurando la fuente Segoe UI...", "Set-ArkanoSystemFont",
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
        var dialog = new OpenFileDialog
        {
            Title = "Elige un skin de Rainmeter",
            Filter = "Skins de Rainmeter (*.rmskin)|*.rmskin",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            await InstallSkinAsync(dialog.FileName);
        }
    }

    private Task<BotResult> InstallSkinAsync(string path) =>
        Operation.RunAsync("Abriendo el instalador de skins de Rainmeter...", "Install-ArkanoRainmeterSkin",
            new Dictionary<string, object> { ["Path"] = path });
}
