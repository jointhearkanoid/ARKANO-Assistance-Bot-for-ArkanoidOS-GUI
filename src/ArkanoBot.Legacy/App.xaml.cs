using System.Windows;
using System.Windows.Threading;
using ArkanoBot.Services;
using Wpf.Ui.Appearance;

namespace ArkanoBot;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppLog.Error("Excepción no controlada", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLog.Error("Tarea con excepción no observada", args.Exception);
            args.SetObserved();
        };

        AppLog.Info($"ARKANO {AppInfo.Version} (WPF) en {OsInfo.Summary}; {OsInfo.DotNetFramework}; " +
                    $"Windows PowerShell {PowerShellRuntime.InstalledVersion ?? "no encontrado"}.");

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

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("Error en la interfaz", e.Exception);
        MessageBox.Show(
            $"Ocurrió un error inesperado y ARKANO intentará continuar.\n\n{e.Exception.Message}\n\nDetalles en: {AppLog.LogFolder}",
            "ARKANO", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
