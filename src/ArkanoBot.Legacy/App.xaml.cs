using System.Windows;
using System.Windows.Threading;
using ArkanoBot.Services;
using ArkanoBot.Views.Pages;
using Wpf.Ui.Appearance;

namespace ArkanoBot;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        L.Apply(LanguageSetting.Current);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppLog.Error("Excepción no controlada", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLog.Error("Tarea con excepción no observada", args.Exception);
            args.SetObserved();
        };

        AppLog.Info($"ARKANO {AppInfo.Version} (WPF) en {OsInfo.Summary}; {OsInfo.DotNetFramework}; " +
                    $"Windows PowerShell {PowerShellRuntime.InstalledVersion ?? L.T("no encontrado")}.");

        // Windows 10/11 tienen modo claro u oscuro; Windows 7 y 8.1 no, y ahí se usa el tema claro.
        ApplicationThemeManager.Apply(OsInfo.IsWindows10OrNewer ? ApplicationThemeManager.GetSystemTheme() switch
        {
            SystemTheme.Dark or SystemTheme.Glow or SystemTheme.CapturedMotion => ApplicationTheme.Dark,
            _ => ApplicationTheme.Light,
        } : ApplicationTheme.Light);

        // El motor tarda unos segundos en cargar los módulos: se prepara mientras se abre la ventana.
        _ = ArkanoBotService.Instance.InitializeAsync();

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    /// <summary>Aplica el idioma y vuelve a crear la ventana (en Acerca de) para que todos los textos cambien.</summary>
    public static void ChangeLanguage(string language)
    {
        LanguageSetting.Save(language);
        L.Apply(language);
        OptimizationPage.ResetCatalog();

        var old = Current.MainWindow!;
        var bounds = old.RestoreBounds;
        var window = new MainWindow(typeof(SettingsPage))
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = bounds.Left,
            Top = bounds.Top,
            Width = bounds.Width,
            Height = bounds.Height,
            WindowState = old.WindowState,
        };
        Current.MainWindow = window;   // Antes de cerrar la anterior: la app termina al cerrarse MainWindow.
        window.Show();
        old.Close();
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("Error en la interfaz", e.Exception);
        MessageBox.Show(
            L.F("Ocurrió un error inesperado y ARKANO intentará continuar.\n\n{0}\n\nDetalles en: {1}", e.Exception.Message, AppLog.LogFolder),
            "ARKANO", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
