using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace ArkanoBot.Controls;

/// <summary>
/// Fila de ajuste: icono, título, descripción y, a la derecha, su contenido (botones, listas...).
/// Es un control sin XAML propio (plantilla en Styles\Brand.xaml) para que las páginas puedan nombrar los
/// controles que colocan dentro; un UserControl con XAML no lo permite.
/// Usa los iconos de WPF UI (Fluent System Icons, incluidos en Wpf.Ui.dll) y no los glifos de Segoe MDL2
/// Assets de la versión WinUI: esa fuente no existe en Windows 7 ni en 8.1.
/// </summary>
public class SettingRow : ContentControl
{
    public static readonly DependencyProperty SymbolProperty =
        DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(SettingRow), new PropertyMetadata(SymbolRegular.Settings24));

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public SymbolRegular Symbol
    {
        get => (SymbolRegular)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
