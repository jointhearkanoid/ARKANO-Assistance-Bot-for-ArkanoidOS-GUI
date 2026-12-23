using System.Windows;
using System.Windows.Threading;
using ArkanoBot.Services;
using ArkanoBot.Views.Onboarding;
using ArkanoBot.Views.Pages;
using Wpf.Ui.Controls;

namespace ArkanoBot;

public partial class MainWindow : FluentWindow
{
    /// <summary>Ventana de inicio: con el asistente de bienvenida si todavía no se completó.</summary>
    public MainWindow() : this(typeof(DashboardPage), showOnboarding: !OnboardingSetting.IsCompleted)
    {
    }

    public MainWindow(Type startPage, bool showOnboarding = false)
    {
        InitializeComponent();
        Title = $"ARKANO Assistance Bot {AppInfo.ShortVersion}";
        TitleBar.Title = Title;
        Dialogs.Host = DialogHost;
        Shell.Attach(RootNavigation);
        if (showOnboarding)
        {
            ShowOnboarding(startPage);
        }
        else
        {
            Loaded += (_, _) => RootNavigation.Navigate(startPage);
        }
    }

    private void ShowOnboarding(Type startPage)
    {
        var onboarding = new OnboardingView();
        onboarding.Finished += (_, _) =>
        {
            OnboardingHost.Content = null;
            OnboardingHost.Visibility = Visibility.Collapsed;
            RootNavigation.Visibility = Visibility.Visible;
            // La navegación estaba oculta: hay que esperar a que se cree su contenido.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => RootNavigation.Navigate(startPage)));
        };
        RootNavigation.Visibility = Visibility.Collapsed;
        OnboardingHost.Content = onboarding;
        OnboardingHost.Visibility = Visibility.Visible;
    }
}
