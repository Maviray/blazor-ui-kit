using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Material.Components.Spinner;
using Microsoft.AspNetCore.Components.Forms;

namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     The descriptions of the parameters that components inherit, keyed by the class that declares them. A page
///     replaces one where its component behaves differently.
/// </summary>
public static class SharedParameterDescriptions
{
    public const string NO_EFFECT = "Has no effect on this component.";

    /// <summary>
    ///     What <c>InferFromModelAttributes</c> does on every field. A page adds what its field reads besides.
    /// </summary>
    public const string INFERENCE =
        "Reads the attributes of the bound model property. While `Label` is empty, the label is the name from `[Display]` " +
        "or `[DisplayName]`, or else the property's name split into words. `[Required]` has the same effect as `Required`.";

    private static readonly Dictionary<(Type DeclaringType, string RowName), string> DESCRIPTIONS = new()
    {
        [(typeof(MaviComponentBase), "Id")] = "The component's id. A unique one is generated when you don't set it.",
        [(typeof(MaviComponentBase), "Class")] = "Extra CSS classes for the component.",
        [(typeof(MaviComponentBase), "Style")] = "Inline CSS for the component.",
        [(typeof(MaviComponentBase), "Title")] = "Text shown as the component's tooltip.",

        [(typeof(MaviAttributesComponent), "AdditionalAttributes")] =
            "Any other HTML attributes you set on the component, which it adds to its element.",

        [(typeof(MaviInputBase<>), "Id")] = "The id of the input's control. A unique one is generated when you don't set it.",
        [(typeof(MaviInputBase<>), "Width")] = "CSS classes that set the input's width, such as `w-full`.",
        [(typeof(MaviInputBase<>), "Style")] = "Inline CSS for the input.",
        [(typeof(MaviInputBase<>), "Title")] = "Text shown as the input's tooltip.",
        [(typeof(MaviInputBase<>), "ThemeColorScheme")] = "The theme color of the input, such as its focused or checked state.",
        [(typeof(MaviInputBase<>), "ElementSize")] = "The size of the input: small, regular or large.",
        [(typeof(MaviInputBase<>), "Label")] =
            "The label text. When it's empty, a text-style field takes one from the model property unless " +
            "`InferFromModelAttributes` is off.",
        [(typeof(MaviInputBase<>), "HelperText")] = "A hint shown below the input while it shows no error message.",
        [(typeof(MaviInputBase<>), "DisplayHelperText")] = "Set to `false` to hide the helper text without clearing `HelperText`.",
        [(typeof(MaviInputBase<>), "Required")] =
            "Shows the required mark on a labelled field that is neither disabled nor read-only, and sets `aria-required`. " +
            "It validates nothing by itself: for that, the model needs `[Required]` on a nullable or reference property.",
        [(typeof(MaviInputBase<>), "Disabled")] = "Disables the input, so the user can't use it.",
        [(typeof(MaviInputBase<>), "Readonly")] = "Shows the value but stops the user from changing it.",
        [(typeof(MaviInputBase<>), "Class")] = "Extra CSS classes for the input's outer element, the one that `Width` sizes.",

        [(typeof(MaviMaterialInputBase<>), "StartIcon")] =
            "Icon font classes for an icon at the start of the field.",
        [(typeof(MaviMaterialInputBase<>), "EndIcon")] =
            "Icon font classes for a clickable icon at the end of the field.",
        [(typeof(MaviMaterialInputBase<>), "EndIconAlternative")] =
            "Icon font classes that take the place of `EndIcon` after a click on it, and give it back on the next one.",
        [(typeof(MaviMaterialInputBase<>), "OnEndIconClick")] = "Runs when the user clicks the end icon.",
        [(typeof(MaviMaterialInputBase<>), "EndIconDisabled")] = "Disables the end icon's button while the field stays usable.",
        [(typeof(MaviMaterialInputBase<>), "ButtonLabel")] =
            "The accessible name and tooltip of the end icon's button. The default is \"Action\".",
        [(typeof(MaviMaterialInputBase<>), "InferFromModelAttributes")] = INFERENCE,
        [(typeof(MaviMaterialInputBase<>), "Immediate")] =
            "On text, number, date and text area inputs, updates the bound value on each keystroke instead of on commit.",
        [(typeof(MaviMaterialInputBase<>), "ShowErrorText")] =
            "Shows the field's validation messages below it, in place of the helper text.",

        [(typeof(MaviButtonBase), "ButtonRole")] = "The HTML type of the button: `Button`, `Submit` or `Reset`.",
        [(typeof(MaviButtonBase), "ThemeColorScheme")] = "The theme color of the button.",
        [(typeof(MaviButtonBase), "ElementSize")] = "The size of the button: small, regular or large.",
        [(typeof(MaviButtonBase), "TextTransform")] = "The letter case of the button's text.",
        [(typeof(MaviButtonBase), "ElementVariant")] = "The button's style: filled, outlined or text only.",
        [(typeof(MaviButtonBase), "Disabled")] = "Disables the button.",
        [(typeof(MaviButtonBase), "OnClick")] = "Runs when the button is clicked. Further clicks are ignored until it finishes.",

        [(typeof(MaviSpinnerBase), "ElementSize")] = "The size of the spinner: small, regular or large.",
        [(typeof(MaviSpinnerBase), "ThemeColorScheme")] = "The theme color of the spinner.",
        [(typeof(MaviSpinnerBase), "Scale")] =
            "A factor from -1 to 1 used instead of the size from `ElementSize`; " +
            "0 or a value outside that range keeps the size's own.",
        [(typeof(MaviSpinnerBase), "AriaLabel")] = "The accessible name of the spinner.",
        [(typeof(MaviSpinnerBase), "AdditionalAttributes")] =
            "Any other HTML attributes, such as `data-testid`, which the spinner adds to its root element.",

        [(typeof(InputBase<>), "@bind-Value")] = "The input's value, bound both ways.",
        [(typeof(InputBase<>), "AdditionalAttributes")] =
            "Any other HTML attributes you set on the input, which it adds to its control.",
        [(typeof(InputBase<>), "DisplayName")] =
            "Names the field in its parse messages, in place of the label. The number, date and checkbox inputs have " +
            "such messages; on the others it has no effect."
    };

    public static string? Find(Type declaringType, string rowName)
    {
        var definition = declaringType.IsGenericType ? declaringType.GetGenericTypeDefinition() : declaringType;

        return DESCRIPTIONS.GetValueOrDefault((definition, rowName));
    }
}
