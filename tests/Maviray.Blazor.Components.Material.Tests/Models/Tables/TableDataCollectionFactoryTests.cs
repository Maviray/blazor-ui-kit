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

    [Fact]
    public void RowActions_CarryTheirRowsIdentifiers_AlsoWhenRowsShareAnAction()
    {
        var shared = new MaviTableRowContextMenuItem { Key = "delete", Title = "Delete" };

        var collection = TableDataCollectionFactory.FromDataSource(
            [new Owner { Id = 7, Guid = "seven", ContextMenu = [shared] }, new Owner { Id = 8, Guid = "eight", ContextMenu = [shared] }]);

        collection.Rows.Select(row => (row.ContextActions[0].RowId, row.ContextActions[0].RowGuid, row.ContextActions[0].Key))
            .Should().Equal((7, "seven", "delete"), (8, "eight", "delete"));
        (shared.RowId, shared.RowGuid).Should().Be((0, null), "the app's own objects stay as they are");
    }

    [Fact]
    public void RowActions_KeepWhatTheAppSet()
    {
        var action = new OwnAction { RowId = 42, RowGuid = "mine", Id = 3, Disabled = true, Note = "kept" };

        var collection = TableDataCollectionFactory.FromDataSource([new Owner { Id = 7, Guid = "seven", ContextMenu = [action] }]);

        var copy = collection.Rows[0].ContextActions[0].Should().BeOfType<OwnAction>("an app's own action type is kept").Which;
        copy.Should().BeEquivalentTo(action);
    }

    private static IEnumerable<string> Values(TableDataCollection collection, string column) =>
        collection.Rows.Select(row => row.GetCell(column)!.Value);

    private sealed class OwnAction : MaviTableRowContextMenuItem
    {
        public string? Note { get; init; }
    }

    private sealed class Owner : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu { get; init; } = [];
    }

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
