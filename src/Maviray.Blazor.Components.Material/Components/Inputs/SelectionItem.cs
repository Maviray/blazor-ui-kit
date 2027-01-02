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
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract - the app's selector may return null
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

    /// <summary>
    ///     The value an item stands for: the app's selector, or the item converted to <typeparamref name="TValue" />,
    ///     which may be the nullable form of its type. The default of <typeparamref name="TValue" /> when it can't be.
    /// </summary>
    public static TValue Value<TItem, TValue>(TItem item, Func<TItem, TValue>? valueSelector)
    {
        if (item == null)
            return default!;

        if (valueSelector != null)
        {
            return valueSelector(item);
        }

        // If TItem and TValue are the same type, cast directly
        if (typeof(TItem) == typeof(TValue))
        {
            return (TValue)(object)item;
        }

        // Try to convert. ChangeType has no nullable targets, so it gets the underlying type.
        try
        {
            return (TValue)Convert.ChangeType(item, Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue));
        }
        catch
        {
            return default!;
        }
    }

    private static string? DisplayName(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName();
}
