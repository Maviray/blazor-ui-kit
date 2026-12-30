using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleParameterTableTests : SampleTestBase
{
    private static readonly Dictionary<string, string> DESCRIPTIONS = new() { ["Text"] = "The badge's `text`." };

    private IRenderedComponent<SampleParameterTable> RenderTable(
        Type type,
        string? title = null,
        IReadOnlyDictionary<string, string>? descriptions = null) =>
        Render<SampleParameterTable>(p => p
            .Add(x => x.Type, type)
            .Add(x => x.Title, title)
            .Add(x => x.Descriptions, descriptions));

    private static List<string> Cells(IRenderedComponent<SampleParameterTable> cut, string name) =>
        cut.FindAll("tbody tr")
            .Select(row => row.QuerySelectorAll("td").Select(cell => cell.TextContent).ToList())
            .Single(cells => cells[0].StartsWith(name, StringComparison.Ordinal));

    [Fact]
    public void Table_ShowsAComponentsParameters()
    {
        var cut = RenderTable(typeof(MaviBadge), descriptions: DESCRIPTIONS);

        cut.FindAll("thead th").Select(cell => cell.TextContent).Should().Equal("Parameter", "Type", "Default", "Description");
        cut.FindAll("tbody tr").Should().HaveCount(cut.Instance.Rows.Count).And.HaveCount(9);
        Cells(cut, "Text").Should().Equal("Text", "string?", "—", "The badge's text.");
        Cells(cut, "Id").Take(3).Should().Equal("Id", "string?", "generated");
        cut.FindAll("tbody code").Select(code => code.TextContent).Should().Contain(["Text", "string?", "text"])
            .And.NotContain("generated");
    }

    [Fact]
    public void Table_OfATypeThatIsNotAComponent_ListsProperties() =>
        RenderTable(typeof(MaviToastNotification)).Find("thead th").TextContent.Should().Be("Property");

    [Fact]
    public void Title_IsAHeading_OnlyWhenSet()
    {
        RenderTable(typeof(MaviBadge)).FindAll("h3").Should().BeEmpty();
        RenderTable(typeof(MaviBadge), "MaviBadge").Find("h3").TextContent.Should().Be("MaviBadge");
    }

    [Fact]
    public void Table_LabelsRequiredParameters() =>
        Cells(RenderTable(typeof(MaviDrawer)), "Heading")[0].Should().Be("Heading (required)");

    [Fact]
    public void MissingDescription_ShowsDash() =>
        Cells(RenderTable(typeof(MaviBadge)), "Text")[3].Should().Be("—");

    [Fact]
    public void ParentRerender_DoesNotRenderTheTable()
    {
        var cut = RenderTable(typeof(MaviBadge), descriptions: DESCRIPTIONS);
        var rows = cut.Instance.Rows;

        cut.Render(p => p.Add(x => x.Type, typeof(MaviBadge)).Add(x => x.Descriptions, DESCRIPTIONS));

        cut.RenderCount.Should().Be(1);
        cut.Instance.Rows.Should().BeSameAs(rows);
    }

    [Fact]
    public void NewTypeOrDescriptions_RenderTheTableAgain()
    {
        var cut = RenderTable(typeof(MaviBadge), descriptions: DESCRIPTIONS);

        cut.Render(p => p.Add(x => x.Descriptions, new Dictionary<string, string> { ["Text"] = "Other" }));
        Cells(cut, "Text")[3].Should().Be("Other");

        cut.Render(p => p.Add(x => x.Type, typeof(MaviDrawer)));
        Cells(cut, "Heading")[1].Should().Be("string");
    }

    [Fact]
    public void Table_KeepsItsShortCellsOnOneLine() =>
        RenderTable(typeof(MaviBadge)).FindComponent<SampleTable>().Instance.KeepCellsOnOneLine.Should().BeTrue();
}
