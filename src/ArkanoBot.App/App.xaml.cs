using ArkanoBot.Services;
using Microsoft.UI.Xaml;

namespace ArkanoBot;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            AppLog.Error("Excepción no controlada", e.Exception);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppLog.Info($"ARKANO GUI {AppInfo.Version} iniciado.");
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }
}
