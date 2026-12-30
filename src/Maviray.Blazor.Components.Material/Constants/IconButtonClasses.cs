using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Constants;

/// <summary>
///     The classes of a round icon button, which <c>MaviButtonIcon</c> and the round button of <c>MaviDropDownMenu</c>
///     share, so one can stand beside the other. Every class is written out so Tailwind generates it.
/// </summary>
internal static class IconButtonClasses
{
    /// <summary>What every size and variant has in common.</summary>
    public const string SHAPE = "inline-flex items-center justify-center rounded-full font-medium transition-all duration-200 ease-in-out select-none border active:ring-opacity-20";

    public static string Size(ElementSize size) => size switch
    {
        ElementSize.Small => "w-8 h-8 text-sm",
        ElementSize.Large => "w-14 h-14 text-2xl",
        _ => "w-10 h-10 text-base" // Regular
    };

    /// <summary>The fill, text and border of the variant. A disabled button doesn't react to the pointer.</summary>
    public static string Colors(ElementVariant variant, ThemeColorScheme scheme, bool disabled)
    {
        var set = ThemeRoleClasses.For(scheme);
        var filledInteraction = disabled ? "" : $" {set.FillHover} hover:shadow-lg active:shadow-sm";
        var interaction = disabled ? "" : $" {set.TonalHover}";

        return variant switch
        {
            ElementVariant.Outlined => $"bg-transparent border-2 {set.Text} {set.Border}{interaction}",
            ElementVariant.Text => $"bg-transparent border-transparent {set.Text}{interaction}",
            _ => $"border-transparent shadow-md {set.Fill} {set.OnFill}{filledInteraction}" // Filled
        };
    }
}
