using System.Collections.ObjectModel;
using System.Management.Automation;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace ArkanoBot.Models;

/// <summary>Ajuste del catálogo de optimización (tweaks.json).</summary>
public sealed class TweakItem
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Risk { get; init; } = "bajo";
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool Compatible { get; init; } = true;
    public string IncompatibleReason { get; init; } = string.Empty;
    public bool NotRecommendedForTier { get; init; }
    public string Tier { get; init; } = string.Empty;

    public string Summary => Compatible ? Description : L.F("No disponible en esta versión de Windows. {0}", IncompatibleReason).Trim();
    public string RiskText => Risk switch { "alto" => L.T("Riesgo alto"), "medio" => L.T("Riesgo medio"), _ => L.T("Riesgo bajo") };
    public string RiskGlyph => Risk switch { "alto" => "\uE7BA", "medio" => "\uE946", _ => "\uE73E" };
    public Brush RiskBrush => RiskBrushFor(Risk);
    public double CardOpacity => Compatible ? 1 : 0.6;

    public static Brush RiskBrushFor(string risk) => (Brush)Application.Current.Resources[risk switch
    {
        "alto" => "SystemFillColorCriticalBrush",
        "medio" => "SystemFillColorCautionBrush",
        _ => "SystemFillColorSuccessBrush",
    }];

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
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Glyph { get; init; } = "\uE712";
    public string Description { get; init; } = string.Empty;
    public List<TweakItem> Tweaks { get; } = [];
    public string CountText => Tweaks.Count == 1 ? L.T("1 ajuste") : L.F("{0} ajustes", Tweaks.Count);
}

/// <summary>Entrada de un archivo .reg (una clave o un valor), seleccionable en el modo personalizado.</summary>
public sealed partial class TweakEntry : ObservableObject
{
    public int Index { get; init; }
    public string Display { get; init; } = string.Empty;
    public string ValueText { get; init; } = string.Empty;
    public bool Flagged { get; init; }
    public string Reason { get; init; } = string.Empty;
    public bool DefaultSelected { get; init; }
    public bool Optional { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>En "Aplicar todo" los interruptores sólo muestran lo que se aplicará; en "Personalizar" se pueden cambiar.</summary>
    [ObservableProperty]
    public partial bool IsEditable { get; set; }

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
            "SetValue" => $"= {(data.Length > 120 ? data[..117] + "..." : data)}",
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

    private static string ShortKey(string key) => key
        .Replace("HKEY_LOCAL_MACHINE", "HKLM", StringComparison.OrdinalIgnoreCase)
        .Replace("HKEY_CURRENT_USER", "HKCU", StringComparison.OrdinalIgnoreCase)
        .Replace("HKEY_CLASSES_ROOT", "HKCR", StringComparison.OrdinalIgnoreCase)
        .Replace("HKEY_USERS", "HKU", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Entradas de un mismo archivo .reg.</summary>
public sealed class TweakFileGroup
{
    public required string Label { get; init; }
    public required string File { get; init; }
    public bool Optional { get; init; }
    public ObservableCollection<TweakEntry> Entries { get; } = [];

    public string Header => Optional ? L.F("{0} (opcional)", Label) : Label;
    public string Caption => Optional
        ? L.F("Extra opcional de ARKANO ({0}). No se incluye en \"Aplicar todo\".", File)
        : (Label == File ? string.Empty : $"{File} · ") + (Entries.Count == 1 ? L.T("1 entrada") : L.F("{0} entradas", Entries.Count));
}

/// <summary>Copia de seguridad del Registro creada al aplicar un ajuste.</summary>
public sealed class BackupItem
{
    public required string Path { get; init; }
    public required string Description { get; init; }
    public DateTime? Date { get; init; }
    public string DateText => Date?.ToString(L.T("dddd d 'de' MMMM 'de' yyyy, HH:mm")) ?? string.Empty;
}

/// <summary>Programa que se inicia con Windows.</summary>
public sealed partial class StartupItem : ObservableObject
{
    public required PSObject Source { get; init; }
    public required string Name { get; init; }
    public string Command { get; init; } = string.Empty;
    public string Scope { get; init; } = string.Empty;

    [ObservableProperty]
    public partial bool Enabled { get; set; }

    public string Caption => $"{Scope} · {Command}";
}

/// <summary>App preinstalada que se puede desinstalar.</summary>
public sealed partial class BloatItem : ObservableObject
{
    public required PSObject Source { get; init; }
    public required string Name { get; init; }
    public string FullName { get; init; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
