using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;

namespace ArkanoBot.Models;

/// <summary>Programa del catálogo del bot (src\data\software.json), con su estado en este equipo.</summary>
public sealed partial class SoftwareItem : ObservableObject
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public bool Compatible { get; init; } = true;
    public string IncompatibleReason { get; init; } = string.Empty;
    public bool RecommendedForPlus { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(ActionText), nameof(CanInstall), nameof(InstalledVisibility))]
    public partial bool Installed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInstall), nameof(BusyVisibility))]
    public partial bool IsBusy { get; set; }

    public string Glyph => Category switch
    {
        "Navegadores" => "\uE774",
        "Multimedia" => "\uE8B2",
        "Personalización" => "\uE771",
        _ => "\uE90F",
    };

    public string StatusText =>
        !Compatible ? IncompatibleReason :
        Installed ? "Instalado" :
        RecommendedForPlus ? $"{Category} · Recomendado para ArkanoidOS + (Plus) y VIP" :
        Category;

    public string ActionText => Installed ? "Reinstalar" : "Instalar";
    public bool CanInstall => Compatible && !IsBusy;
    public Visibility InstalledVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
}
