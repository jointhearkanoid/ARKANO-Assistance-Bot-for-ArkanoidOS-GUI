using System.Windows;
using System.Windows.Controls;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Wpf.Ui.Controls;

namespace ArkanoBot.Views.Pages;

public partial class TweakGroupPage : Page, IArkanoPage
{
    public TweakGroupPage()
    {
        InitializeComponent();
    }

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not TweakCategory category)
        {
            return;
        }
        CategoryIcon.Symbol = category.Symbol;
        TitleText.Text = category.Name;
        DescriptionText.Text = category.Description;
        TweakList.ItemsSource = category.Tweaks;
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Shell.GoBack();

    private void Tweak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CardAction { Tag: TweakItem tweak })
        {
            Shell.Navigate(typeof(TweakPage), tweak);
        }
    }
}
