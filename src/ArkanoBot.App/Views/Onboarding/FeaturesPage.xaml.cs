using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace ArkanoBot.Views.Onboarding;

public sealed partial class FeaturesPage : Page
{
    private sealed record Slide(string Title, string? Highlight, string Body);

    // Textos de los Frames 2 a 6 del diseño de Figma.
    private static readonly Slide[] Slides =
    [
        new("All-in-one. No more file downloads.", null,
            "By simply having me installed, you don't need to manually download and install your favorite programs! I am an almost all-in-one bot, " +
            "which installs your most common and used programs to help you get started with your newly installed ArkanoidOS or if you require new " +
            "programs having ArkanoidOS installed for quite some time.\n" +
            "It's as simple as selecting the program, hitting Install, and you're done! I'll take care of the hard work ;)"),
        new("A system tailored to your needs. Now easier than ever.", null,
            "Gone are the days when you have to follow complicated (and some risky) procedures to get a Windows that fits you. What do you think: " +
            "I'm your in-system mechanic too! Simple things like switching between dark and light modes, transparency effects, emphasis colors and " +
            "applying system fonts are now much easier to do.\n" +
            "Just specify what you need and I'll work for it within the system without you moving anything :)"),
        new("From 500MB of RAM available - ", "to 3GB of RAM available.",
            "I've got you covered when it comes to the performance of your PC. If you find yourself in a performance pinch, come to me and I'll get " +
            "those pesky performance suckers out of your way! Work more, create more, play more, study more and be more you; worry less about " +
            "fixing performance problems yourself."),
        new("Make your PC's performance a plus. A toolbox always at hand.", null,
            "Did you know that your Windows hides in its guts super useful tools that will help you get the most out of it in useful tasks? Well... I've " +
            "consolidated them into one convenient toolbox! I also leave it in your hands, so that you can use it through me whenever you need it.\n" +
            "The extended functionalities of your PC don't have to be exclusive or hard to find!"),
        new("Always protected against unforeseen events. That's how your ArkanoidOS experience should be.", null,
            "A good ArkanoidOS user is always one step ahead of disasters or unforeseen events! And as your assistant within the system, it is also " +
            "part of my mission. That's why I'm giving you a quick and easy way to enable System Protection, so you can create restore points and use " +
            "them to recover your PC from disasters in case something I do wreaks havoc on the system, or if you suddenly get a virus or something " +
            "accidentally goes wrong and the system malfunctions.\n\nA dynamic duo always ahead of disasters!"),
    ];

    private int _index = -1;

    public FeaturesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { ShowSlide(0); Focus(FocusState.Programmatic); };
    }

    private void ShowSlide(int index)
    {
        if (index == _index)
        {
            return;
        }
        _index = index;
        SlideHost.Content = BuildSlide(Slides[index]);
        if (Pager.SelectedPageIndex != index)
        {
            Pager.SelectedPageIndex = index;
        }
    }

    private FrameworkElement BuildSlide(Slide slide)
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
            App.MainWindow?.NavigateRoot(typeof(WelcomePage), slideFromRight: false);
        }
        else
        {
            ShowSlide(_index - 1);
        }
    }

    private void GoNext()
    {
        if (_index == Slides.Length - 1)
        {
            App.MainWindow?.NavigateRoot(typeof(ReadyPage));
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
