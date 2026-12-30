using System.Reflection;
using Maviray.Blazor.Components.Material.Constants;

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

    private static string[] Classes(string heading) =>
        ((string)typeof(Tailwind.Theme.Typography).GetField(heading)!.GetRawConstantValue()!).Split(' ');

    private static int? Size(string[] classes, string prefix) =>
        classes.Where(c => c.StartsWith(prefix, StringComparison.Ordinal))
            .Select(c => Array.IndexOf(SIZES_BY_HEIGHT, c[prefix.Length..]))
            .Where(index => index >= 0)
            .Cast<int?>()
            .SingleOrDefault();
}
