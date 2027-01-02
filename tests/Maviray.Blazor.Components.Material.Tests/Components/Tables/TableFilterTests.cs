using Maviray.Blazor.Components.Core.Attributes;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

/// <summary>The filter boxes, which behave alike in both tables: what they show and which rows remain must agree.</summary>
public abstract class TableFilterTests<TTable> : ComponentTestBase
    where TTable : MaviInMemoryTableBase
{
    private const string NAME = "filter-Name-";
    private const string COLOUR = "filter-Colour-";
    private const string NO_DATA = "No data available to display";

    private static TimeSpan Delay => TimeSpan.FromMilliseconds(300);

    private readonly FakeTimeProvider _time = new();

    private List<Fruit> _fruits =
    [
        new() { Name = "Apple", Colour = "Red" },
        new() { Name = "Apricot", Colour = "Orange" },
        new() { Name = "Cherry", Colour = "Red" }
    ];

    protected TableFilterTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void TwoBoxesChangedWithinTheDelay_AreBothApplied()
    {
        var cut = RenderTable();

        Type(cut, NAME, "Ap");
        _time.Advance(Delay / 2);
        Type(cut, COLOUR, "Red");
        _time.Advance(Delay);

        WaitForRows(cut, "Apple");
    }

    [Fact]
    public void SeveralChangesInOneBox_ApplyTheLast()
    {
        var cut = RenderTable();

        Type(cut, NAME, "Cher");
        _time.Advance(Delay / 2);
        Type(cut, NAME, "Apr");
        _time.Advance(Delay - TimeSpan.FromMilliseconds(1));

        RowNames(cut).Should().HaveCount(3, "the delay starts again with each change");

        _time.Advance(TimeSpan.FromMilliseconds(1));

        WaitForRows(cut, "Apricot");
    }

    [Fact]
    public void ClearingABox_WhileAnotherIsPending_AppliesBoth()
    {
        var cut = RenderTable();
        Type(cut, NAME, "Ap");
        _time.Advance(Delay);
        WaitForRows(cut, "Apple", "Apricot");

        Type(cut, NAME, "");
        Type(cut, COLOUR, "Red");
        _time.Advance(Delay);

        WaitForRows(cut, "Apple", "Cherry");
    }

    [Fact]
    public void AFilterWithoutAMatch_ShowsTheNoDataText_UntilARowMatches()
    {
        var cut = RenderTable();

        Type(cut, NAME, "Plum");
        _time.Advance(Delay);

        WaitForAssertion(() => cut.Markup.Should().Contain(NO_DATA));
        Box(cut, NAME).GetAttribute("value").Should().Be("Plum", "the box stays, so the filter can be changed");

        Type(cut, NAME, "Cher");
        _time.Advance(Delay);

        WaitForRows(cut, "Cherry");
        cut.Markup.Should().NotContain(NO_DATA);
    }

    [Fact]
    public void AFilterWithoutAMatch_ShowsTheAppsNoDataContent()
    {
        var cut = RenderTable();
        cut.Render(p => p.Add(x => x.NoDataContent, "<p>No such fruit</p>"));

        Type(cut, NAME, "Plum");
        _time.Advance(Delay);

        WaitForAssertion(() => cut.FindAll("p").Select(p => p.TextContent).Should().Equal("No such fruit"));
        cut.Markup.Should().NotContain(NO_DATA);
    }

    [Fact]
    public async Task Disposing_WithAFilterPending_DoesNotFilterAnyMore()
    {
        var collection = TableDataCollectionFactory.FromDataSource(_fruits);
        var cut = RenderTable(() => collection);
        Type(cut, NAME, "Cher");

        await DisposeComponentsAsync();
        _time.Advance(Delay);

        collection.FilteredRows.Should().HaveCount(3);
    }

    [Fact]
    public async Task Refresh_KeepsTheRowsFilteredAsTheBoxesSay()
    {
        var cut = RenderTable();
        Type(cut, NAME, "Ap");
        _time.Advance(Delay);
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
        _time.Advance(Delay);
        await cut.Find("button[aria-label='Last page']").ClickAsync();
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
            return new()
            {
                Columns = [column],
                Rows = _fruits.Select(f => new MaviTableRow { Cells = [new() { ColumnKey = column.Key, Value = f.Name }] }).ToList()
            };
        });
        Type(cut, "filter-", "Cher");
        _time.Advance(Delay);
        WaitForRows(cut, "Cherry");

        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Cherry");
        Box(cut, "filter-").GetAttribute("value").Should().Be("Cher");
    }

    [Fact]
    public async Task APendingFilter_AppliedByRefresh_DoesNotReturnToTheFirstPageLater()
    {
        var cut = RenderTable(() =>
        {
            var collection = TableDataCollectionFactory.FromDataSource(
                Enumerable.Range(1, 25).Select(i => new Fruit { Name = $"Apple {i:00}" }).ToList());
            collection.CurrentPage = 2;
            return collection;
        });
        Type(cut, NAME, "Apple");

        await cut.InvokeAsync(cut.Instance.Refresh);
        _time.Advance(Delay);
        await cut.InvokeAsync(() => { });

        RowNames(cut).First().Should().Be("Apple 11");
    }

    [Fact]
    public async Task Refresh_WithoutFilterBoxesAnyMore_ShowsAllRows()
    {
        // The same collection comes back, so it still has the filter that the box set.
        var collection = TableDataCollectionFactory.FromDataSource(_fruits);
        var cut = RenderTable(() => collection);
        Type(cut, NAME, "Cher");
        _time.Advance(Delay);
        WaitForRows(cut, "Cherry");

        cut.Render(p => p.Add(x => x.Parameters, new() { EnableFilters = false }));
        await cut.InvokeAsync(cut.Instance.Refresh);

        RowNames(cut).Should().Equal("Apple", "Apricot", "Cherry");
    }

    protected abstract IEnumerable<string> RowNames(IRenderedComponent<TTable> cut);

    private IRenderedComponent<TTable> RenderTable(Func<TableDataCollection>? fetch = null) =>
        Render<TTable>(p => p
            .Add(x => x.Parameters, new() { EnableFilters = true })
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
