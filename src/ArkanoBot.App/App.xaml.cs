using ArkanoBot.Services;
using Microsoft.UI.Xaml;

namespace ArkanoBot;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        SetLanguage(AppSettings.Current.Language);
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            AppLog.Error("Excepción no controlada", e.Exception);
            e.Handled = true;
        };
    }

    /// <summary>Aplica el idioma a los textos de ARKANO y a los propios de los controles de WinUI.</summary>
    public static void SetLanguage(string language)
    {
        L.Apply(language);
        try
        {
            Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = L.Tag;
        }
        catch (Exception ex)
        {
            AppLog.Warn($"No se pudo cambiar el idioma de los controles: {ex.Message}");
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppLog.Info($"ARKANO GUI {AppInfo.Version} iniciado.");
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }
}
