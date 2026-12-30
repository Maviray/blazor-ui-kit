using System.Reflection;
using Maviray.Blazor.Components.Core.Attributes;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Models.Tables;

public class TableColumnAttributeTests
{
    [Fact]
    public void Alignment_KeepsUnsetApartFromCentred()
    {
        // Read the attributes as an app's server code does: by reflection on a model outside the library.
        var unset = Attribute(nameof(Model.Unset));
        var centred = Attribute(nameof(Model.Centred));
        var columns = TableDataCollectionFactory.FromDataSource([new Model()]).Columns;

        unset.HorizontalTextAlignment.Should().Be(HorizontalPosition.Center);
        unset.IsHorizontalTextAlignmentSet.Should().BeFalse();
        centred.HorizontalTextAlignment.Should().Be(HorizontalPosition.Center);
        centred.IsHorizontalTextAlignmentSet.Should().BeTrue();
        columns.Select(c => (c.HorizontalTextAlignment, c.IsHorizontalTextAlignmentSet))
            .Should().Equal((HorizontalPosition.Center, false), (HorizontalPosition.Center, true));
    }

    private static TableColumnAttribute Attribute(string property) =>
        typeof(Model).GetProperty(property)!.GetCustomAttribute<TableColumnAttribute>()!;

    private sealed class Model : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [TableColumn(1)]
        public string Unset { get; init; } = string.Empty;

        [TableColumn(2, HorizontalPosition.Center)]
        public string Centred { get; init; } = string.Empty;
    }
}
