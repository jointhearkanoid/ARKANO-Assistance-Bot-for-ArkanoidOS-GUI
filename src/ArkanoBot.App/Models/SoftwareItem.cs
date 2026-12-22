using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace ArkanoBot.Models;

/// <summary>Programa del catálogo del bot (src\data\software.json), con su estado en este equipo.</summary>
public sealed partial class SoftwareItem : ObservableObject
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = string.Empty;
    public string CategoryText => L.Bot(Category);
    public string Notes { get; init; } = string.Empty;
    public bool Compatible { get; init; } = true;
    public string IncompatibleReason { get; init; } = string.Empty;
    public bool RecommendedForPlus { get; init; }

    /// <summary>Ejecutable o icono del programa instalado (para mostrar su logotipo).</summary>
    public string IconPath { get; init; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(ActionText), nameof(CanInstall), nameof(InstalledVisibility))]
    public partial bool Installed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInstall), nameof(BusyVisibility))]
    public partial bool IsBusy { get; set; }

    /// <summary>Logotipo del programa; mientras no haya uno se muestra el monograma.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LogoVisibility), nameof(MonogramVisibility))]
    public partial ImageSource? Logo { get; set; }

    public Visibility LogoVisibility => Logo is null ? Visibility.Collapsed : Visibility.Visible;
    public Visibility MonogramVisibility => Logo is null ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Iniciales para el monograma (p. ej. "GC" para Google Chrome, "7Z" para 7-Zip).</summary>
    public string Monogram
    {
        get
        {
            var words = Name.Split([' ', '-', '('], StringSplitOptions.RemoveEmptyEntries)
                            .Where(w => char.IsLetterOrDigit(w[0])).ToArray();
            return words.Length switch
            {
                0 => "?",
                1 => words[0][..Math.Min(2, words[0].Length)].ToUpperInvariant(),
                _ => $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}",
            };
        }
    }

    public string Glyph => Category switch
    {
        "Navegadores" => "\uE774",
        "Multimedia" => "\uE8B2",
        "Personalización" => "\uE771",
        _ => "\uE90F",
    };

    public string Description =>
        !Compatible ? IncompatibleReason :
        Notes.Length > 0 ? Notes :
        RecommendedForPlus ? L.T("Recomendado para ArkanoidOS + (Plus) y VIP.") :
        string.Empty;

    public string StatusText => Installed ? L.T("Instalado") : L.T("No instalado");
    public string ActionText => Installed ? L.T("Reinstalar") : L.T("Instalar");
    public bool CanInstall => Compatible && !IsBusy;
    public Visibility InstalledVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
}
