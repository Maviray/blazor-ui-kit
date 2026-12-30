namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleSectionTests : SampleTestBase
{
    private const string LIVE = "<span id=\"live\">Live</span>";

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, "md:grid-cols-2")]
    [InlineData(3, "md:grid-cols-3")]
    public void Columns_SetTheGrid(int columns, string? expected)
    {
        var cut = Render<SampleSection>(p => p
            .Add(x => x.Title, "Sizes")
            .Add(x => x.Columns, columns)
            .AddChildContent(LIVE));

        var grid = cut.Find("#live").ParentElement!;

        grid.ClassList.Should().Contain(["grid", "grid-cols-1"]);
        grid.ClassList.Where(name => name.StartsWith("md:grid-cols-"))
            .Should().Equal(expected is null ? [] : [expected]);
    }

    [Fact]
    public void TitleAndDescription_AreRendered()
    {
        var cut = Render<SampleSection>(p => p.Add(x => x.Title, "Sizes").Add(x => x.Description, "Set `Size`"));

        cut.Find("section h2").TextContent.Should().Be("Sizes");
        cut.Find("section p code").TextContent.Should().Be("Size");
    }

    [Fact]
    public void Code_RendersOnceBelowTheExamples()
    {
        var cut = Render<SampleSection>(p => p.Add(x => x.Title, "Sizes").Add(x => x.Code, "<A/>").AddChildContent(LIVE));

        cut.FindAll("pre").Should().ContainSingle();
        cut.Find("#live").ParentElement!.NextElementSibling!.NodeName.Should().Be("DIV");
        cut.Find("#live").ParentElement!.NextElementSibling!.QuerySelector("pre").Should().NotBeNull();
    }

    [Fact]
    public void LongDescription_CanWrap() =>
        Render<SampleSection>(p => p.Add(x => x.Title, "Sizes").Add(x => x.Description, "Set `Size`"))
            .Find("p").ClassList.Should().Contain("break-words");

    [Theory]
    [InlineData(null, "mb-4")]
    [InlineData("Set `Size`", "mb-2")]
    public void Title_SpacesItselfFromWhatFollows(string? description, string expected)
    {
        var cut = Render<SampleSection>(p => p.Add(x => x.Title, "Sizes").Add(x => x.Description, description));

        cut.Find("h2").ClassList.Should().Contain(expected);
    }
}
