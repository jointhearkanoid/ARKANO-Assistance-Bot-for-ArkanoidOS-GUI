using System.Collections.ObjectModel;
using System.Management.Automation;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;

namespace ArkanoBot.Models;

/// <summary>Ajuste del catálogo de optimización (tweaks.json).</summary>
public sealed class TweakItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Risk { get; set; } = "bajo";
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Compatible { get; set; } = true;
    public string IncompatibleReason { get; set; } = string.Empty;
    public bool NotRecommendedForTier { get; set; }
    public string Tier { get; set; } = string.Empty;

    public string Summary => Compatible ? Description : L.F("No disponible en esta versión de Windows. {0}", IncompatibleReason).Trim();
    public string RiskText => Risk switch { "alto" => L.T("Riesgo alto"), "medio" => L.T("Riesgo medio"), _ => L.T("Riesgo bajo") };
    public SymbolRegular RiskSymbol => Risk switch { "alto" => SymbolRegular.Warning24, "medio" => SymbolRegular.Info24, _ => SymbolRegular.CheckmarkCircle24 };
    public Brush RiskBrush => RiskBrushFor(Risk);
    public double CardOpacity => Compatible ? 1 : 0.6;

    public static Brush RiskBrushFor(string risk) => (Brush)Application.Current.FindResource(risk switch
    {
        "alto" => "SystemFillColorCriticalBrush",
        "medio" => "SystemFillColorCautionBrush",
        _ => "SystemFillColorSuccessBrush",
    });

    public static TweakItem FromPSObject(PSObject o) => new()
    {
        Id = o.Str("Id"),
        Name = L.Bot(o.Str("Name")),
        Risk = o.Str("Risk"),
        Category = o.Str("Category"),
        Description = L.Bot(o.Str("Description")),
        Compatible = o.Bool("Compatible"),
        IncompatibleReason = L.Bot(o.Str("Reason")),
        NotRecommendedForTier = o.Bool("WarnTier"),
        Tier = o.Str("Tier"),
    };
}

/// <summary>Categoría de ajustes (lista "categories" de tweaks.json).</summary>
public sealed class TweakCategory
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<TweakItem> Tweaks { get; } = [];
    public string CountText => Tweaks.Count == 1 ? L.T("1 ajuste") : L.F("{0} ajustes", Tweaks.Count);

    /// <summary>
    /// Icono de WPF UI para cada categoría. tweaks.json trae glifos de Segoe MDL2 Assets (los usa la versión
    /// WinUI), una fuente que no existe en Windows 7 ni en 8.1.
    /// </summary>
    public SymbolRegular Symbol => Id switch
    {
        "performance" => SymbolRegular.Gauge24,
        "games" => SymbolRegular.Games24,
        "background" => SymbolRegular.AppsList24,
        "privacy" => SymbolRegular.LockClosed24,
        "network" => SymbolRegular.Globe24,
        "interface" => SymbolRegular.PaintBrush24,
        "security" => SymbolRegular.Shield24,
        _ => SymbolRegular.Settings24,
    };
}

/// <summary>Entrada de un archivo .reg (una clave o un valor), seleccionable en el modo personalizado.</summary>
public sealed class TweakEntry : ObservableObject
{
    private bool _isSelected;
    private bool _isEditable;

    public int Index { get; set; }
    public string Display { get; set; } = string.Empty;
    public string ValueText { get; set; } = string.Empty;
    public bool Flagged { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool DefaultSelected { get; set; }
    public bool Optional { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    /// <summary>En "Aplicar todo" los interruptores sólo muestran lo que se aplicará; en "Personalizar" se pueden cambiar.</summary>
    public bool IsEditable
    {
        get => _isEditable;
        set => SetProperty(ref _isEditable, value);
    }

    public Visibility FlagVisibility => Flagged ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ValueVisibility => string.IsNullOrEmpty(ValueText) ? Visibility.Collapsed : Visibility.Visible;

    public static TweakEntry FromPSObject(PSObject o)
    {
        var action = o.Str("Action");
        var key = ShortKey(o.Str("Key"));
        var name = o.Str("Name");
        var data = o.Str("Data");
        var display = action == "DeleteKey" ? L.F("Borrar la clave {0}", key) : $@"{key}\{(name.Length == 0 ? L.T("(Predeterminado)") : name)}";
        var value = action switch
        {
            "SetValue" => $"= {(data.Length > 120 ? data.Substring(0, 117) + "..." : data)}",
            "DeleteValue" => L.T("Se elimina el valor"),
            _ => string.Empty,
        };
        return new TweakEntry
        {
            Index = o.Int("Index"),
            Display = display,
            ValueText = value,
            Flagged = o.Bool("Flagged"),
            Reason = L.Bot(o.Str("Reason")),
            DefaultSelected = o.Bool("DefaultSelected"),
            Optional = o.Bool("Optional"),
            IsSelected = o.Bool("DefaultSelected"),
        };
    }

    private static string ShortKey(string key)
    {
        foreach (var (full, abbr) in new[]
                 {
                     ("HKEY_LOCAL_MACHINE", "HKLM"), ("HKEY_CURRENT_USER", "HKCU"),
                     ("HKEY_CLASSES_ROOT", "HKCR"), ("HKEY_USERS", "HKU"),
                 })
        {
            if (key.StartsWith(full, StringComparison.OrdinalIgnoreCase))
            {
                return abbr + key.Substring(full.Length);
            }
        }
        return key;
    }
}

/// <summary>Entradas de un mismo archivo .reg.</summary>
public sealed class TweakFileGroup
{
    public string Label { get; set; } = string.Empty;
    public string File { get; set; } = string.Empty;
    public bool Optional { get; set; }
    public ObservableCollection<TweakEntry> Entries { get; } = [];

    public string Header => Optional ? L.F("{0} (opcional)", Label) : Label;
    public string Caption => Optional
        ? L.F("Extra opcional de ARKANO ({0}). No se incluye en \"Aplicar todo\".", File)
        : (Label == File ? string.Empty : $"{File} · ") + (Entries.Count == 1 ? L.T("1 entrada") : L.F("{0} entradas", Entries.Count));
}

/// <summary>Copia de seguridad del Registro creada al aplicar un ajuste.</summary>
public sealed class BackupItem
{
    public string Path { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? Date { get; set; }
    public string DateText => Date?.ToString(L.T("dddd d 'de' MMMM 'de' yyyy, HH:mm")) ?? string.Empty;
}

/// <summary>Programa que se inicia con Windows.</summary>
public sealed class StartupItem : ObservableObject
{
    private bool _enabled;

    public PSObject? Source { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;

    public bool Enabled
    {
        get => _enabled;
        set => SetProperty(ref _enabled, value);
    }

    public string Caption => $"{Scope} · {Command}";
}

/// <summary>App preinstalada que se puede desinstalar.</summary>
public sealed class BloatItem : ObservableObject
{
    private bool _isSelected;

    public PSObject? Source { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
