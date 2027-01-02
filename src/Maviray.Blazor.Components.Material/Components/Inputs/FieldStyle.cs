using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The field colors as inline CSS custom properties. They are kept outside the generic input base, so each style
///     is built once for the app instead of once for every value type a field is bound to.
/// </summary>
internal static class FieldStyle
{
    /// <summary>The style of a field with an error.</summary>
    public const string ERROR =
        "--mavi-field-border:var(--theme-alert-text);--mavi-field-border-hover:var(--theme-alert-text);" +
        "--mavi-field-border-focus:var(--theme-alert-text);--mavi-field-text:var(--theme-default-nine);" +
        "--mavi-field-text-focus:var(--theme-alert-text);";

    // Neutral at rest and on hover, the role's text color on focus.
    private static readonly Dictionary<ThemeColorScheme, string> ByScheme =
        Enum.GetValues<ThemeColorScheme>().ToDictionary(scheme => scheme, scheme => Build(ThemeRoleClasses.For(scheme).RoleName));

    /// <summary>The style for <paramref name="scheme" />, or the primary one when the scheme is unknown.</summary>
    public static string For(ThemeColorScheme scheme) =>
        ByScheme.TryGetValue(scheme, out var style) ? style : ByScheme[ThemeColorScheme.Primary];

    private static string Build(string role) =>
        "--mavi-field-border:var(--theme-default-eight);--mavi-field-border-hover:var(--theme-default-ten);" +
        $"--mavi-field-border-focus:var(--theme-{role}-text);--mavi-field-text:var(--theme-default-nine);" +
        $"--mavi-field-text-focus:var(--theme-{role}-text);";
}
