using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Core.Models.Buttons;

public class ButtonModel
{
    public string? Id { get; set; } = $"button_{Guid.NewGuid()}";

    public string? Title { get; set; }

    /// <summary>
    ///     The button's accessible name, for a button whose <see cref="Title" /> doesn't say what it does, such as one
    ///     with only an icon. It takes the place of <see cref="Title" /> for screen readers.
    /// </summary>
    public string? AriaLabel { get; set; }

    /// <summary>
    ///     The HTML type of the button: button, submit or reset.
    /// </summary>
    public ButtonRole ButtonRole { get; set; }

    [Obsolete("It has no effect: the group's own ThemeColorScheme styles every button.")]
    public ThemeColorScheme ButtonType { get; set; }

    [Obsolete("It has no effect: the group's own ElementSize styles every button.")]
    public ElementSize ElementSize { get; set; }

    [Obsolete("It has no effect: the group's own TextTransform styles every button.")]
    public TextTransform TextTransform { get; set; }

    [Obsolete("It has no effect: the group's own ElementVariant styles every button.")]
    public ElementVariant ElementVariant { get; set; }

    public bool Disabled { get; set; }

    [Obsolete("It has no effect: the group's own styling applies to every button. Set Class on MaviButtonGroup instead.")]
    public string Width { get; set; } = "min-w-16";

    public string? StartIcon { get; set; }

    public string? EndIcon { get; set; }
}