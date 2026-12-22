using System.Windows.Markup;

namespace ArkanoBot.Localization;

/// <summary>Texto traducido en XAML: Text="{loc:T Text='Panel de control'}".</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class T : MarkupExtension
{
    public string Text { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Text);
}
