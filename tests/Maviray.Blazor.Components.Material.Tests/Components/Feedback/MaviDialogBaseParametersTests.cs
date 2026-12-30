using System.Reflection;
using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class MaviDialogBaseParametersTests
{
    // By reflection, so a property added later can't be left out.
    [Fact]
    public void Update_CopiesEveryProperty()
    {
        var properties = typeof(MaviDialogBaseParameters).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var source = new MaviDialogBaseParameters();

        foreach (var property in properties)
        {
            var value = OtherThan(property.PropertyType, property.GetValue(source));
            property.SetValue(source, value);
        }

        var target = new MaviDialogBaseParameters();

        target.Update(source);

        foreach (var property in properties)
        {
            property.GetValue(target).Should().Be(property.GetValue(source), $"Update copies {property.Name}");
        }
    }

    private static object OtherThan(Type type, object? current)
    {
        if (type == typeof(bool))
            return !(bool)current!;

        if (type == typeof(string))
            return $"not {current}";

        if (type.IsEnum)
            return Enum.GetValues(type).Cast<object>().First(value => !value.Equals(current));

        throw new NotSupportedException($"Give the test a value for {type.Name}.");
    }
}
