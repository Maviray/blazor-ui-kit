using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviCssGridTableFilterTests : TableFilterTests<MaviCssGridTable>
{
    protected override IEnumerable<string> RowNames(IRenderedComponent<MaviCssGridTable> cut) =>
        cut.FindAll("[role=rowgroup] + [role=rowgroup] > [role=row] > [role=cell]:first-child").Select(cell => cell.TextContent.Trim());
}
