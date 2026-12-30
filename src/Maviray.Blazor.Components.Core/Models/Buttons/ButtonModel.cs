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

    public ButtonRole ButtonRole { get; set; }

    public ThemeColorScheme ButtonType { get; set; }

    public ElementSize ElementSize { get; set; }

    public TextTransform TextTransform { get; set; }

    public ElementVariant ElementVariant { get; set; }

    public bool Disabled { get; set; }

    public string Width { get; set; } = "min-w-16";

    public string? StartIcon { get; set; }

    public string? EndIcon { get; set; }
}