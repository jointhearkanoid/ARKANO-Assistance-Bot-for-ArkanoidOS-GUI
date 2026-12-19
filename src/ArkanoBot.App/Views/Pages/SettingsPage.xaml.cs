using ArkanoBot.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ArkanoBot.Views.Pages;

public sealed partial class SettingsPage : Page
{
    private bool _loading = true;

    public SettingsPage()
    {
        InitializeComponent();
        VersionText.Text = $"ARKANO Assistance Bot for ArkanoidOS · versión {AppInfo.Version}";
        ThemeBox.SelectedItem = ThemeBox.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(i => Equals(i.Tag, AppSettings.Current.Theme)) ?? ThemeBox.Items[0];
        _loading = false;
    }

    private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ThemeBox.SelectedItem is not ComboBoxItem { Tag: string theme })
        {
            return;
        }
        AppSettings.Current.Theme = theme;
        AppSettings.Current.Save();
        App.MainWindow?.ApplyTheme(theme);
    }

    private void ClearData_Click(object sender, RoutedEventArgs e)
    {
        SystemInfoService.ClearCache();
        ShowDone("Datos del equipo borrados.");
    }

    private void ResetOnboarding_Click(object sender, RoutedEventArgs e)
    {
        AppSettings.Current.OnboardingCompleted = false;
        AppSettings.Current.Save();
        ShowDone("El asistente de bienvenida se mostrará la próxima vez que abras ARKANO.");
    }

    private async void OpenLogs_Click(object sender, RoutedEventArgs e) =>
        await Windows.System.Launcher.LaunchFolderPathAsync(AppLog.LogFolder);

    private void ShowDone(string message)
    {
        DoneBar.Message = message;
        DoneBar.IsOpen = true;
    }
}
