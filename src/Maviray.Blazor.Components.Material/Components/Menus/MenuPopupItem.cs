using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Components.Menus;

/// <summary>
///     An item of a <see cref="MaviMenuPopup" />. It renders as a link when it has an <see cref="Href" />, and as a
///     button otherwise.
/// </summary>
/// <param name="Text">The text the item shows. Typed letters jump to the next item whose text starts with them.</param>
public sealed record MenuPopupItem(string Text)
{
    /// <summary>The address the item links to. An item without one is a button.</summary>
    public string? Href { get; init; }

    /// <summary>
    ///     Whether following the link loads the whole page. The link gets <c>target="_top"</c>, so Blazor's router
    ///     leaves it to the browser, and Space follows it with a forced load.
    /// </summary>
    public bool RequireFullPageReload { get; init; }

    /// <summary>
    ///     Whether the item is disabled. A disabled item can still be focused with the arrow keys, but choosing it
    ///     does nothing.
    /// </summary>
    public bool Disabled { get; init; }

    /// <summary>The item's tooltip, for example its full text when <see cref="Text" /> is shortened.</summary>
    public string? Title { get; init; }

    /// <summary>
    ///     Icon font classes of the icon before the text. When any item of a menu has one, the items without keep its
    ///     space, so the texts line up.
    /// </summary>
    public string? Icon { get; init; }

    /// <summary>Whether the item is the current one. It is emphasised, and marked with <c>aria-current</c>.</summary>
    public bool Selected { get; init; }

    /// <summary>The text of a pill after the item's text.</summary>
    public string? BadgeText { get; init; }

    /// <summary>The theme color of the <see cref="BadgeText" /> pill.</summary>
    public ThemeColorScheme BadgeColor { get; init; }
}
