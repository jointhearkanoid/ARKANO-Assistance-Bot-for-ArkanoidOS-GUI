using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArkanoBot.Models;

/// <summary>Programa del catálogo del bot (src\data\software.json), con su estado en este equipo.</summary>
public sealed class SoftwareItem : ObservableObject
{
    private bool _installed;
    private bool _isBusy;
    private ImageSource? _logo;

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string CategoryText => L.Bot(Category);
    public string Notes { get; set; } = string.Empty;
    public bool Compatible { get; set; } = true;
    public string IncompatibleReason { get; set; } = string.Empty;
    public bool RecommendedForPlus { get; set; }

    /// <summary>Ejecutable o icono del programa instalado (para mostrar su logotipo).</summary>
    public string IconPath { get; set; } = string.Empty;

    public bool Installed
    {
        get => _installed;
        set
        {
            if (SetProperty(ref _installed, value))
            {
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(ActionText));
                OnPropertyChanged(nameof(InstalledVisibility));
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanInstall));
                OnPropertyChanged(nameof(BusyVisibility));
            }
        }
    }

    /// <summary>Logotipo del programa; mientras no haya uno se muestra el monograma.</summary>
    public ImageSource? Logo
    {
        get => _logo;
        set
        {
            if (SetProperty(ref _logo, value))
            {
                OnPropertyChanged(nameof(LogoVisibility));
                OnPropertyChanged(nameof(MonogramVisibility));
            }
        }
    }

    public Visibility LogoVisibility => Logo is null ? Visibility.Collapsed : Visibility.Visible;
    public Visibility MonogramVisibility => Logo is null ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Iniciales para el monograma (p. ej. "GC" para Google Chrome, "7Z" para 7-Zip).</summary>
    public string Monogram
    {
        get
        {
            var words = Name.Split(new[] { ' ', '-', '(' }, StringSplitOptions.RemoveEmptyEntries)
                            .Where(w => char.IsLetterOrDigit(w[0])).ToArray();
            return words.Length switch
            {
                0 => "?",
                1 => words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpperInvariant(),
                _ => $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}",
            };
        }
    }

    public Wpf.Ui.Controls.SymbolRegular Symbol => Category switch
    {
        "Navegadores" => Wpf.Ui.Controls.SymbolRegular.Globe24,
        "Multimedia" => Wpf.Ui.Controls.SymbolRegular.Video24,
        "Personalización" => Wpf.Ui.Controls.SymbolRegular.PaintBrush24,
        _ => Wpf.Ui.Controls.SymbolRegular.Wrench24,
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
