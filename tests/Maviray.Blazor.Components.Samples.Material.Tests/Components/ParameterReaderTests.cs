using System.Globalization;
using System.Reflection;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Inputs;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class ParameterReaderTests
{
    private const string NO_DEFAULT = "—";

    public static TheoryData<Type> LibraryComponents => new(new[] { typeof(MaviComponentBase).Assembly, typeof(MaviBadge).Assembly }
        .SelectMany(assembly => assembly.GetExportedTypes())
        .Where(type => !type.IsAbstract && typeof(ComponentBase).IsAssignableFrom(type)));

    private static IEnumerable<string> Names(Type type) => ParameterReader.Read(type).Select(row => row.Name);

    private static ParameterRow Row(Type type, string name) => ParameterReader.Read(type).Single(row => row.Name == name);

    [Fact]
    public void OwnParametersFirst_ThenInherited() =>
        Names(typeof(MaviBadge)).Should().Equal(
            "Icon", "Text", "ThemeColorScheme", "ElementSize", "OnClick", "Id", "Class", "Style", "Title");

    [Fact]
    public void BindingRow_ComesFirst() =>
        Names(typeof(MaviInputString)).Take(2).Should().Equal("@bind-Value", "MaxLength");

    [Fact]
    public void ValueTrio_IsOneBindingRow()
    {
        var names = Names(typeof(MaviMultiSelect<,>)).ToList();

        // 36 parameters, of which the three of the binding make one row.
        names.Should().HaveCount(34);
        names.Should().Contain("@bind-Value").And.NotContain(["Value", "ValueChanged", "ValueExpression"]);
    }

    [Fact]
    public void ValueWithoutValueChanged_IsNotABinding() =>
        Names(typeof(MaviProgressCircular)).Should().Contain("Value").And.NotContain("@bind-Value");

    [Theory]
    [InlineData(typeof(MaviDropdown<,>), "@bind-Value", "TValue?", NO_DEFAULT)]
    [InlineData(typeof(MaviInputString), "@bind-Value", "string?", NO_DEFAULT)]
    [InlineData(typeof(MaviDropdown<,>), "OnSelectionChanged", "EventCallback<ValueChangedCallbackParameters<TValue?>>", NO_DEFAULT)]
    [InlineData(typeof(MaviAutoComplete<>), "OnSearch", "Func<string, Task<IEnumerable<TItem?>>>?", NO_DEFAULT)]
    [InlineData(typeof(MaviInputNumber<>), "Min", "decimal?", NO_DEFAULT)]
    [InlineData(typeof(MaviButton), "Width", "string", "\"min-w-16\"")]
    [InlineData(typeof(MaviButton), "Id", "string?", "generated")]
    [InlineData(typeof(MaviButton), "AdditionalAttributes", "Dictionary<string, object>", "[]")]
    [InlineData(typeof(MaviInputString), "Label", "string", "\"\"")]
    [InlineData(typeof(MaviInputString), "MaxLength", "int", "3000")]
    [InlineData(typeof(MaviBadge), "ElementSize", "ElementSize", "Regular")]
    [InlineData(typeof(MaviDialog), "MaviDialogBaseParameters", "MaviDialogBaseParameters", "new()")]
    [InlineData(typeof(MaviToastNotification), "Closable", "bool", "true")]
    [InlineData(typeof(MaviToastNotification), "CreatedAt", "DateTimeOffset", "default")]
    public void Row_HasItsTypeAndDefault(Type type, string name, string expectedType, string expectedDefault)
    {
        var row = Row(type, name);

        row.Type.Should().Be(expectedType);
        row.Default.Should().Be(expectedDefault);
    }

    [Theory]
    [InlineData(typeof(MaviAutoComplete<>), "OnSearch")]
    [InlineData(typeof(MaviDrawer), "Heading")]
    [InlineData(typeof(MaviToastNotification), "Id")]
    public void Row_IsRequired(Type type, string name) => Row(type, name).Required.Should().BeTrue();

    [Fact]
    public void OptionalParameter_IsNotRequired() => Row(typeof(MaviBadge), "Text").Required.Should().BeFalse();

    [Fact]
    public void PropertyWithoutSetter_HasNoRow() =>
        Names(typeof(MaviToastNotification)).Should().Contain("CreatedAt").And.NotContain("CreatedAtOrNow");

    [Fact]
    public void Default_UnderGermanCulture_IsInvariant()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            Row(typeof(HalfScaleComponent), "Scale").Default.Should().Be("0.5");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Theory]
    [MemberData(nameof(LibraryComponents))]
    public void EveryLibraryComponent_CanBeRead(Type type)
    {
        var parameters = type.GetProperties()
            .Where(property => property.IsDefined(typeof(ParameterAttribute)))
            .Select(property => property.Name)
            .Distinct()
            .ToList();
        var isBound = parameters.Contains("Value") && parameters.Contains("ValueChanged");
        var expected = isBound
            ? parameters.Except(["ValueChanged", "ValueExpression"]).Select(name => name == "Value" ? "@bind-Value" : name)
            : parameters;

        var rows = ParameterReader.Read(type);

        rows.Select(row => row.Name).Should().BeEquivalentTo(expected);
        rows.Should().OnlyContain(row => row.Type.Length > 0 && !row.Type.Contains('`') && row.Default.Length > 0);
    }
}
