using ArkanoBot.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ArkanoBot.Views.Pages;

public sealed partial class TweakGroupPage : Page
{
    public TweakGroupPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not TweakCategory category)
        {
            return;
        }
        CategoryIcon.Glyph = category.Glyph;
        TitleText.Text = category.Name;
        DescriptionText.Text = category.Description;
        TweakList.ItemsSource = category.Tweaks;
    }

    private void Tweak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TweakItem tweak })
        {
            ShellPage.Current?.Navigate(typeof(TweakPage), tweak);
        }
    }
}
