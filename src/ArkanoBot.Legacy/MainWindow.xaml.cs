using System.Windows;
using ArkanoBot.Views.Pages;
using Wpf.Ui.Controls;

namespace ArkanoBot;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        Title = $"ARKANO Assistance Bot {Services.AppInfo.ShortVersion}";
        TitleBar.Title = Title;
        Loaded += (_, _) => RootNavigation.Navigate(typeof(DashboardPage));
    }
}
