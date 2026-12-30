using Maviray.Blazor.Components.Core.Attributes;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

/// <summary>The filter boxes, which behave alike in both tables: what they show and which rows remain must agree.</summary>
public abstract class TableFilterTests<TTable> : ComponentTestBase
    where TTable : MaviInMemoryTableBase
{
    private const string NAME = "filter-Name-";

    private List<Fruit> _fruits =
    [
        new() { Name = "Apple", Colour = "Red" },
        new() { Name = "Apricot", Colour = "Orange" },
        new() { Name = "Cherry", Colour = "Red" }
    ];

    protected TableFilterTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Refresh_KeepsTheRowsFilteredAsTheBoxesSay()
    {
        var cut = RenderTable();
        Type(cut, NAME, "Ap");
        WaitForRows(cut, "Apple", "Apricot");
        _fruits = [.. _fruits, new() { Name = "Grape", Colour = "Green" }];

        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Apple", "Apricot", "Grape");
        Box(cut, NAME).GetAttribute("value").Should().Be("Ap");
    }

    [Fact]
    public async Task Refresh_AppliesATypedFilterThatIsStillPending()
    {
        var cut = RenderTable();
        Type(cut, NAME, "Cher");

        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Cherry");
        Box(cut, NAME).GetAttribute("value").Should().Be("Cher");
    }

    [Fact]
    public async Task Refresh_OfTheSameCollection_WithFewerPages_ShowsItsLastPage()
    {
        var collection = TableDataCollectionFactory.FromDataSource(
            Enumerable.Range(1, 25).Select(i => new Fruit { Name = $"Apple {i:00}" }).ToList());
        var cut = RenderTable(() => collection);
        Type(cut, NAME, "Apple");
        await Task.Delay(TimeSpan.FromMilliseconds(500), Xunit.TestContext.Current.CancellationToken);
        cut.Find("button[aria-label='Last page']").Click();
        collection.Rows.RemoveRange(12, 13);

        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Apple 11", "Apple 12");
    }

    [Fact]
    public async Task Refresh_KeepsTheFiltersOfColumnsBuiltWithNewKeys()
    {
        // A collection built by hand gets new column keys each time unless the app sets them.
        var cut = RenderTable(() =>
        {
            var column = new MaviTableColumn { Title = "Name" };
            return new TableDataCollection
            {
                Columns = [column],
                Rows = _fruits.Select(f => new MaviTableRow { Cells = [new() { ColumnKey = column.Key, Value = f.Name }] }).ToList()
            };
        });
        Type(cut, "filter-", "Cher");
        WaitForRows(cut, "Cherry");

        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Cherry");
        Box(cut, "filter-").GetAttribute("value").Should().Be("Cher");
    }

    protected abstract IEnumerable<string> RowNames(IRenderedComponent<TTable> cut);

    private IRenderedComponent<TTable> RenderTable(Func<TableDataCollection>? fetch = null) =>
        Render<TTable>(p => p
            .Add(x => x.Parameters, new TableParameters { EnableFilters = true })
            .Add(x => x.FetchData, () => Task.FromResult(fetch?.Invoke() ?? TableDataCollectionFactory.FromDataSource(_fruits))));

    // The box whose id starts with the given text; ids are "filter-{column key}-{table id}".
    private static AngleSharp.Dom.IElement Box(IRenderedComponent<TTable> cut, string idStart) => cut.Find($"input[id^='{idStart}']");

    private static void Type(IRenderedComponent<TTable> cut, string idStart, string text) => Box(cut, idStart).Input(text);

    private void WaitForRows(IRenderedComponent<TTable> cut, params string[] names) =>
        WaitForAssertion(() => RowNames(cut).Should().Equal(names));

    private sealed class Fruit : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [TableColumn(1)]
        public string Name { get; init; } = string.Empty;

        [TableColumn(2)]
        public string Colour { get; init; } = string.Empty;
    }
}
