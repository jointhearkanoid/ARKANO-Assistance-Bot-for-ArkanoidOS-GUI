using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = System.Windows.Controls.TextBox;

namespace ArkanoBot.Services;

/// <summary>Diálogos de confirmación comunes, dentro de la ventana principal (ContentDialog de WPF UI).</summary>
public static class Dialogs
{
    /// <summary>Lo asigna la ventana principal: capa donde se muestran los diálogos.</summary>
    public static ContentDialogHost? Host { get; set; }

    public static async Task<bool> ConfirmAsync(string title, string message,
        string? primaryText = null, string? closeText = null, bool primaryIsDefault = false)
    {
        var dialog = Create(title, Wrap(message), closeText);
        dialog.PrimaryButtonText = primaryText ?? L.T("Continuar");
        dialog.DefaultButton = primaryIsDefault ? ContentDialogButton.Primary : ContentDialogButton.Close;
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>
    /// Confirmación reforzada para acciones delicadas: el botón sólo se activa al escribir
    /// <paramref name="expected"/> (igual que en la versión de consola).
    /// </summary>
    public static async Task<bool> TypeToConfirmAsync(string title, string message, string expected, string primaryText)
    {
        var box = new TextBox { Margin = new Thickness(0, 8, 0, 0) };
        var panel = new StackPanel();
        panel.Children.Add(Wrap(message));
        panel.Children.Add(new TextBlock
        {
            Text = L.F("Para confirmar, escribe {0}:", expected),
            Margin = new Thickness(0, 12, 0, 0),
            FontWeight = FontWeights.SemiBold,
            Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("TextFillColorPrimaryBrush"),
        });
        panel.Children.Add(box);
        var dialog = Create(title, panel, L.T("Cancelar"));
        dialog.PrimaryButtonText = primaryText;
        dialog.DefaultButton = ContentDialogButton.Close;
        dialog.IsPrimaryButtonEnabled = false;
        box.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled =
            string.Equals(box.Text.Trim(), expected, StringComparison.OrdinalIgnoreCase);
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public static async Task InfoAsync(string title, string message)
    {
        await Create(title, Wrap(message), L.T("Aceptar")).ShowAsync();
    }

    /// <summary>Diálogo con contenido propio (p. ej. un cuadro de texto para la clave de Office).</summary>
    public static async Task<bool> ShowAsync(string title, object content, string primaryText, string? closeText = null)
    {
        var dialog = Create(title, content, closeText);
        dialog.PrimaryButtonText = primaryText;
        dialog.DefaultButton = ContentDialogButton.Primary;
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>Abre una URL, una carpeta o un programa con el shell de Windows.</summary>
    public static void Open(string target)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Error($"No se pudo abrir {target}", ex);
        }
    }

    private static ContentDialog Create(string title, object content, string? closeText)
    {
        var host = Host ?? throw new InvalidOperationException(L.T("La ventana principal todavía no está lista."));
        return new ContentDialog(host)
        {
            Title = title,
            Content = content,
            CloseButtonText = closeText ?? L.T("Cancelar"),
            DialogMaxWidth = 560,
        };
    }

    private static TextBlock Wrap(string message) => new()
    {
        Text = message,
        TextWrapping = TextWrapping.Wrap,
        Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("TextFillColorPrimaryBrush"),
    };
}
