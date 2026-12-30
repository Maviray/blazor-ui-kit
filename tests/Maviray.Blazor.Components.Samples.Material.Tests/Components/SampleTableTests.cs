namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleTableTests : SampleTestBase
{
    private static readonly string[] COLUMNS = ["Name", "Description"];
    private static readonly string[][] ROWS = [["Hide", "Closes it"], ["Display", "Opens `it`"]];

    [Fact]
    public void Table_HasAHeaderPerColumn_AndARowPerRow()
    {
        var cut = Render<SampleTable>(p => p.Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS));

        cut.FindAll("thead th[scope=col]").Select(th => th.TextContent).Should().Equal(COLUMNS);
        cut.FindAll("tbody tr").Should().HaveCount(2);
        cut.FindAll("tbody tr:last-child td").Select(td => td.TextContent).Should().Equal("Display", "Opens it");
        cut.Find("tbody code").TextContent.Should().Be("it");
    }

    [Fact]
    public void WideTable_ScrollsInsideItsWrapper() =>
        Render<SampleTable>(p => p.Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS))
            .Find("table").ParentElement!.ClassList.Should().Contain("overflow-x-auto");

    [Fact]
    public void LastColumn_KeepsAMinimumWidth()
    {
        var cut = Render<SampleTable>(p => p.Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS));

        cut.FindAll("tbody td:last-child").Should().OnlyContain(td => td.ClassList.Contains("min-w-64"));
        cut.FindAll("tbody td:first-child").Should().OnlyContain(td => !td.ClassList.Contains("min-w-64"));
    }

    [Fact]
    public void Title_IsAHeading_OnlyWhenSet()
    {
        Render<SampleTable>(p => p.Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS))
            .FindAll("h3").Should().BeEmpty();

        Render<SampleTable>(p => p.Add(x => x.Title, "Methods").Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS))
            .Find("h3").TextContent.Should().Be("Methods");
    }

    [Fact]
    public void KeepCellsOnOneLine_LetsOnlyTheLastColumnWrap()
    {
        var cut = Render<SampleTable>(p => p
            .Add(x => x.Columns, COLUMNS)
            .Add(x => x.Rows, ROWS)
            .Add(x => x.KeepCellsOnOneLine, true));

        cut.FindAll("tbody td:first-child").Should().OnlyContain(td => td.ClassList.Contains("whitespace-nowrap"));
        cut.FindAll("tbody td:last-child").Should().OnlyContain(td => !td.ClassList.Contains("whitespace-nowrap"));
    }

    [Fact]
    public void Cells_MayWrap_ByDefault() =>
        Render<SampleTable>(p => p.Add(x => x.Columns, COLUMNS).Add(x => x.Rows, ROWS))
            .FindAll("tbody td").Should().OnlyContain(td => !td.ClassList.Contains("whitespace-nowrap"));
}
