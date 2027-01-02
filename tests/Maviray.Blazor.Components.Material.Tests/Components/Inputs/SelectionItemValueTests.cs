namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class SelectionItemValueTests : ComponentTestBase
{
    private const string ID = "pick";

    public SelectionItemValueTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Fact]
    public async Task Dropdown_BindsAnEnum_ToItsNullableForm()
    {
        Shade? value = null;
        var cut = Render<MaviDropdown<Shade, Shade?>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, Enum.GetValues<Shade>()));

        await cut.Find($"#{ID}").ClickAsync(new());
        await cut.FindAll("[role=option]").Single(o => o.TextContent.Trim() == "Dark").ClickAsync(new());

        value.Should().Be(Shade.Dark);
        cut.Find($"#{ID}").TextContent.Trim().Should().Be("Dark");
    }

    [Fact]
    public async Task Dropdown_BindsAnInt_ToItsNullableForm()
    {
        int? value = null;
        var cut = Render<MaviDropdown<int, int?>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, [7, 8]));

        await cut.Find($"#{ID}").ClickAsync(new());
        await cut.FindAll("[role=option]").Single(o => o.TextContent.Trim() == "8").ClickAsync(new());

        value.Should().Be(8);
        cut.Find($"#{ID}").TextContent.Trim().Should().Be("8");
    }

    [Fact]
    public async Task MultiSelect_BindsEnumsAndInts_ToTheirNullableForms()
    {
        List<Shade?> shades = [];
        var cut = Render<MaviMultiSelect<Shade, Shade?>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, shades, v => shades = v!)
            .Add(x => x.Items, Enum.GetValues<Shade>()));
        List<int?> numbers = [];
        var numberCut = Render<MaviMultiSelect<int, int?>>(p => p
            .Add(x => x.Id, "numbers")
            .Bind(x => x.Value, numbers, v => numbers = v!)
            .Add(x => x.Items, [7, 8]));

        await cut.Find($"#{ID}").ClickAsync(new());
        await cut.Find($"#{ID}-option-1").ClickAsync(new());
        await numberCut.Find("#numbers").ClickAsync(new());
        await numberCut.Find("#numbers-option-1").ClickAsync(new());

        shades.Should().Equal(Shade.Dark);
        numbers.Should().Equal(8);
    }

    private enum Shade
    {
        // ReSharper disable once UnusedMember.Local - read through Enum.GetValues
        Light,
        Dark
    }
}
