using ArkanoBot.Services;
using ArkanoBot.Views.Pages;
using Wpf.Ui.Controls;

namespace ArkanoBot;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        Title = $"ARKANO Assistance Bot {AppInfo.ShortVersion}";
        TitleBar.Title = Title;
        Dialogs.Host = DialogHost;
        Shell.Attach(RootNavigation);
        Loaded += (_, _) => RootNavigation.Navigate(typeof(DashboardPage));
    }
}
