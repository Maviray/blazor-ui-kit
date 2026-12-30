using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     How <c>MaviDropdown</c> and <c>MaviMultiSelect</c> read one of their items.
/// </summary>
internal static class SelectionItem
{
    /// <summary>
    ///     The text an item shows: the app's selector, an enum member's <c>[Display]</c> name, or <c>ToString()</c>.
    /// </summary>
    public static string Text<TItem>(TItem item, Func<TItem, string>? textSelector)
    {
        if (item == null)
            return string.Empty;

        if (textSelector != null)
        {
            return textSelector(item) ?? string.Empty;
        }

        if (item is Enum enumItem)
        {
            var displayName = DisplayName(enumItem);
            if (!string.IsNullOrEmpty(displayName))
            {
                return displayName;
            }
        }

        return item.ToString() ?? string.Empty;
    }

    private static string? DisplayName(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName();
}
