using Maviray.Blazor.Components.Core.Attributes;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Models.Tables;

public class TableDataCollectionFactoryTests
{
    [Fact]
    public void BoolColumn_WithoutLabels_ReadsTrueAndFalse()
    {
        var collection = TableDataCollectionFactory.FromDataSource(
            [new Flags { Plain = true, Optional = false }, new Flags { Plain = false }]);

        Values(collection, nameof(Flags.Plain)).Should().Equal("True", "False");
        Values(collection, nameof(Flags.Optional)).Should().Equal("False", "");
        Values(collection, nameof(Flags.Aligned)).Should().Equal("False", "False");
    }

    [Fact]
    public void BoolColumn_WithLabels_ReadsTheLabels()
    {
        var collection = TableDataCollectionFactory.FromDataSource([new Flags { Labelled = true }, new Flags()]);

        Values(collection, nameof(Flags.Labelled)).Should().Equal("Yes", "No");
    }

    [Fact]
    public void BoolColumn_WithAnEmptyLabel_StaysBlank()
    {
        var collection = TableDataCollectionFactory.FromDataSource([new Flags { Marked = true }, new Flags()]);

        Values(collection, nameof(Flags.Marked)).Should().Equal("x", "");
    }

    private static IEnumerable<string> Values(TableDataCollection collection, string column) =>
        collection.Rows.Select(row => row.GetCell(column)!.Value);

    private sealed class Flags : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [TableColumn(1)]
        public bool Plain { get; init; }

        [TableColumn(2)]
        public bool? Optional { get; init; }

        [TableColumn(3, HorizontalPosition.Right)]
        public bool Aligned { get; init; }

        [TableColumn(4, "Yes", "No")]
        public bool Labelled { get; init; }

        [TableColumn(5, "x", "")]
        public bool Marked { get; init; }
    }
}
