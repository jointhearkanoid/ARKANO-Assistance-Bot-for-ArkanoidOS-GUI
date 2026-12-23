using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class FeaturesPage : Page
{
    private readonly OnboardingSlide[] _slides = OnboardingSlide.All;

    private int _index = -1;    // Diapositiva elegida
    private int _shown = -1;    // Diapositiva en pantalla (va por detrás durante el fundido)
    private bool _changing;
    private bool _leaving;

    public FeaturesPage()
    {
        InitializeComponent();
        // Todas se cargan al entrar, para que ninguna aparezca a mitad del fundido.
        foreach (var slide in _slides)
        {
            var art = new Image
            {
                Source = new BitmapImage(new Uri($"ms-appx:///Assets/Onboarding/{slide.Art}.png")),
                Opacity = 0,
            };
            AutomationProperties.SetAccessibilityView(art, AccessibilityView.Raw);   // Decorativa
            ArtHost.Children.Add(art);
        }
        Loaded += (_, _) => { ShowSlide(0); Focus(FocusState.Programmatic); };
    }

    private async void ShowSlide(int index)
    {
        if (index == _index || _leaving)
        {
            return;
        }
        _index = index;
        if (Pager.SelectedPageIndex != index)
        {
            Pager.SelectedPageIndex = index;
        }
        if (_changing)
        {
            return;   // El fundido en curso mostrará la última diapositiva elegida.
        }

        _changing = true;
        if (_shown >= 0)
        {
            await Fade.OutAsync(ArtHost.Children[_shown], SlideHost);
        }
        _changing = false;
        if (_leaving)
        {
            return;
        }
        _shown = _index;
        SlideHost.Content = BuildSlide(_slides[_shown]);
        await Fade.InAsync(ArtHost.Children[_shown], SlideHost);
    }

    private async void Leave(Type page, bool slideFromRight)
    {
        if (_leaving)
        {
            return;
        }
        _leaving = true;
        if (_shown >= 0)
        {
            await Fade.OutAsync(ArtHost.Children[_shown], SlideHost);
        }
        App.MainWindow?.NavigateRoot(page, slideFromRight: slideFromRight);
    }

    private FrameworkElement BuildSlide(OnboardingSlide slide)
    {
        var title = new TextBlock { Style = (Style)Application.Current.Resources["OnboardingTitleStyle"] };
        title.Inlines.Add(new Run { Text = slide.Title });
        if (slide.Highlight is not null)
        {
            var underline = new Underline();
            underline.Inlines.Add(new Run { Text = slide.Highlight });
            var span = new Span { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["ArkanoHighlightBrush"] };
            span.Inlines.Add(underline);
            title.Inlines.Add(span);
        }

        var body = new StackPanel { Spacing = 8 };
        foreach (var paragraph in slide.Body.Split('\n'))
        {
            body.Children.Add(new TextBlock
            {
                Style = (Style)Application.Current.Resources["OnboardingBodyStyle"],
                Text = paragraph,
            });
        }

        var panel = new StackPanel { Spacing = 16, MaxWidth = 900 };
        panel.Children.Add(title);
        panel.Children.Add(body);
        return panel;
    }

    private void Previous_Click(object sender, RoutedEventArgs e) => GoPrevious();

    private void Next_Click(object sender, RoutedEventArgs e) => GoNext();

    private void GoPrevious()
    {
        if (_index == 0)
        {
            Leave(typeof(WelcomePage), slideFromRight: false);
        }
        else
        {
            ShowSlide(_index - 1);
        }
    }

    private void GoNext()
    {
        if (_index == _slides.Length - 1)
        {
            Leave(typeof(ReadyPage), slideFromRight: true);
        }
        else
        {
            ShowSlide(_index + 1);
        }
    }

    private void Pager_SelectedIndexChanged(PipsPager sender, PipsPagerSelectedIndexChangedEventArgs args) =>
        ShowSlide(sender.SelectedPageIndex);

    private void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Left) { GoPrevious(); e.Handled = true; }
        else if (e.Key == VirtualKey.Right) { GoNext(); e.Handled = true; }
    }
}
