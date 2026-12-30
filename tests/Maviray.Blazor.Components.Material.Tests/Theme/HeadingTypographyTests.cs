using System.Reflection;
using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class HeadingTypographyTests
{
    private static readonly string[] SIZES_BY_HEIGHT =
        ["xs", "sm", "base", "lg", "xl", "2xl", "3xl", "4xl", "5xl", "6xl", "7xl", "8xl", "9xl"];

    public static TheoryData<string> Headings =>
        new(typeof(Tailwind.Theme.Typography).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(constant => constant.Name)
            .Where(name => name.StartsWith("HEADING_", StringComparison.Ordinal)));

    [Theory]
    [MemberData(nameof(Headings))]
    public void PhoneSize_IsNotLargerThanTheSizeFromSmUp(string heading)
    {
        var classes = Classes(heading);
        var phone = Size(classes, "text-");
        var fromSmUp = Size(classes, "sm:text-");

        phone.Should().NotBeNull();
        (fromSmUp ?? phone).Should().BeGreaterThanOrEqualTo(phone!.Value);
    }

    [Theory]
    [MemberData(nameof(Headings))]
    public void TextColor_IsAThemeColorThatReadsOnWhite(string heading)
    {
        var classes = Classes(heading);

        classes.Should().NotContain(c => Regex.IsMatch(c, @"^text-[a-z]+-\\d+$"), "stock colors ignore the theme");
        ContrastRatio.Between(ThemeVariables.ResolveHex(ThemeVariables.InClass(classes, "text")), "#FFFFFF")
            .Should().BeGreaterThanOrEqualTo(4.5);
    }

    private static string[] Classes(string heading) =>
        ((string)typeof(Tailwind.Theme.Typography).GetField(heading)!.GetRawConstantValue()!).Split(' ');

    private static int? Size(string[] classes, string prefix) =>
        classes.Where(c => c.StartsWith(prefix, StringComparison.Ordinal))
            .Select(c => Array.IndexOf(SIZES_BY_HEIGHT, c[prefix.Length..]))
            .Where(index => index >= 0)
            .Cast<int?>()
            .SingleOrDefault();
}
