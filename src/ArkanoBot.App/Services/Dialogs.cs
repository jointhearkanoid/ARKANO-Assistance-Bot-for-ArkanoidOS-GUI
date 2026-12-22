using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ArkanoBot.Services;

/// <summary>Diálogos de confirmación comunes.</summary>
public static class Dialogs
{
    public static async Task<bool> ConfirmAsync(XamlRoot root, string title, string message,
        string? primaryText = null, string? closeText = null, bool primaryIsDefault = false)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = primaryText ?? L.T("Continuar"),
            CloseButtonText = closeText ?? L.T("Cancelar"),
            DefaultButton = primaryIsDefault ? ContentDialogButton.Primary : ContentDialogButton.Close,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>
    /// Confirmación reforzada para acciones delicadas: el botón sólo se activa al escribir
    /// <paramref name="expected"/> (igual que en la versión de consola).
    /// </summary>
    public static async Task<bool> TypeToConfirmAsync(XamlRoot root, string title, string message, string expected, string primaryText)
    {
        var box = new TextBox { PlaceholderText = expected, Margin = new Thickness(0, 12, 0, 0) };
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock
        {
            Text = L.F("Para confirmar, escribe {0}:", expected),
            Margin = new Thickness(0, 12, 0, 0),
            Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"],
        });
        panel.Children.Add(box);
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = panel,
            PrimaryButtonText = primaryText ?? L.T("Continuar"),
            CloseButtonText = L.T("Cancelar"),
            DefaultButton = ContentDialogButton.Close,
            IsPrimaryButtonEnabled = false,
        };
        box.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled =
            string.Equals(box.Text.Trim(), expected, StringComparison.OrdinalIgnoreCase);
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public static async Task InfoAsync(XamlRoot root, string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = L.T("Aceptar"),
        };
        await dialog.ShowAsync();
    }

    /// <summary>Abre una URL, una carpeta o un URI del sistema (ms-settings:, windowsdefender:...).</summary>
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
}
