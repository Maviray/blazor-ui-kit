using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviInMemoryTableFilterTests : TableFilterTests<MaviInMemoryTable>
{
    protected override IEnumerable<string> RowNames(IRenderedComponent<MaviInMemoryTable> cut) =>
        cut.FindAll("tbody tr > td:first-child").Select(cell => cell.TextContent.Trim());
}
