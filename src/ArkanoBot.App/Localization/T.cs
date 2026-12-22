using Microsoft.UI.Xaml.Markup;

namespace ArkanoBot.Localization;

/// <summary>Texto traducido en XAML: Text="{loc:T Text='Panel de control'}".</summary>
[MarkupExtensionReturnType(ReturnType = typeof(string))]
public sealed partial class T : MarkupExtension
{
    public string Text { get; set; } = string.Empty;

    protected override object ProvideValue() => L.T(Text);
}
