using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class WelcomePage : Page
{
    public WelcomePage()
    {
        InitializeComponent();
    }

    private void Start_Click(object sender, RoutedEventArgs e) =>
        App.MainWindow?.NavigateRoot(typeof(FeaturesPage));
}
