using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.TablesAndGrids;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

public class PageMaviCssGridTableTests : SampleTestBase
{
    [Fact]
    public void Demo_ShowsTheClickedCell()
    {
        var cut = Render<PageMaviCssGridTable>();

        FirstTable(cut).Find("[role='cell'] button.truncate").Click();

        cut.Markup.Should().Contain("Last row click: Item 0, column String");
    }

    [Fact]
    public void Demo_ShowsTheActionChosenOnARow()
    {
        var cut = Render<PageMaviCssGridTable>();

        ChooseFirst(cut, 1);

        cut.Markup.Should().Contain("Last row action: Edit, item 0");
    }

    [Fact]
    public void Demo_ShowsTheActionChosenForTheTable()
    {
        var cut = Render<PageMaviCssGridTable>();

        ChooseFirst(cut, 0);

        cut.Markup.Should().Contain("Last table action: Export to CSV");
    }

    // The table's own menu comes first, then one for each row.
    private static void ChooseFirst(IRenderedComponent<PageMaviCssGridTable> cut, int menu)
    {
        FirstTable(cut).FindAll("[aria-haspopup='menu']")[menu].Click();
        FirstTable(cut).Find("[role='menuitem']").Click();
    }

    private static IRenderedComponent<MaviCssGridTable> FirstTable(IRenderedComponent<PageMaviCssGridTable> cut) =>
        cut.FindComponents<MaviCssGridTable>()[0];
}
