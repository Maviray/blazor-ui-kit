using System.Globalization;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Menus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Components.Tables;

public abstract class MaviInMemoryTableBase : MaviComponentBase, IAsyncDisposable
{
    // The header and the footer share one background and one text color, the theme's table roles.
    private protected const string HEADER_BACKGROUND_CLASS = "bg-(--theme-table-header)";
    private protected const string HEADER_TEXT_CLASS = "text-(--theme-on-table-header)";

    // The color of the table's outline and of the lines between its rows.
    private protected const string BORDER_COLOR_CLASS = "border-(--theme-table-border)";

    // A column's title in the header: small, uppercase and letter-spaced.
    private protected const string COLUMN_TITLE_CLASS = "text-xs font-semibold uppercase tracking-wider leading-5 font-ui";

    // The cells of a navigational column.
    private protected const string NAVIGATIONAL_CELL_CLASS = "cursor-pointer font-semibold";

    // A filter applies this long after the last change in a box.
    private static readonly TimeSpan FILTER_DELAY = TimeSpan.FromMilliseconds(300);

    // One timer for all boxes: it applies every column changed since it last did.
    private ITimer? _filterDebounceTimer;
    private readonly HashSet<string> _pendingFilters = [];
    private TimeProvider? _timeProvider;

    // The texts of the filter boxes by column key. The table keeps them, so a new collection is filtered like the last one.
    private Dictionary<string, string> _filterTexts = new();

    private bool _needsRender = true;
    private List<MaviTableColumn>? _visibleColumnsCache;

    private readonly TableParameters _defaultParameters = new();

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    // The app's TimeProvider when it registers one, so the delay of the filters can be driven in tests.
    private TimeProvider Time => _timeProvider ??= Services.GetService<TimeProvider>() ?? TimeProvider.System;

    protected TableDataCollection? Collection;
    protected IEnumerable<MaviTableContextMenuItem>? MainMenuItems;

    [Parameter]
    public Func<Task<TableDataCollection>>? FetchData { get; set; }

    [Parameter]
    public Func<Task<IEnumerable<MaviTableContextMenuItem>>>? ConstructContextMenu { get; set; }

    [Parameter]
    public TableParameters? Parameters { get; set; }

    [Parameter]
    public EventCallback<MaviTableContextMenuItem> OnMainContextMenuClick { get; set; }

    [Parameter]
    public EventCallback<TableClickData> OnRowClick { get; set; }

    [Parameter]
    public EventCallback<MaviTableRowContextMenuItem> OnRowContextMenuClick { get; set; }

    [Parameter]
    public RenderFragment? NoDataContent { get; set; }

    // The parameters the app passed, or the defaults when it passed none. Parameters itself stays as the app set it.
    protected TableParameters EffectiveParameters => Parameters ?? _defaultParameters;

    public TableRowContextMenuDisplayStyle TableRowContextMenuDisplayStyle => EffectiveParameters.TableRowContextMenuDisplayStyle;
    public string ContextMenuId => $"context-menu-{Id}";

    protected IReadOnlyList<MaviTableColumn> VisibleColumns =>
        _visibleColumnsCache ??= Collection?.Columns
            .Where(c => c.Visible)
            .OrderBy(c => c.Sequence)
            .ToList() ?? [];

    protected BackdropOpacity BackdropOpacity => EffectiveParameters.BackdropOpacity;
    protected ZIndex ZIndex => EffectiveParameters.ZIndex;

    public virtual int TotalEffectiveColumnsNumber
    {
        get
        {
            var collectionColumns = Collection?.Columns.Count(c => c.Visible) ?? 0;
            return collectionColumns + 1; // +1 for action column
        }
    }

    // public List<MaviTableRow> Rows => DataCollection?.Rows;

    protected override async Task OnInitializedAsync()
    {
        await RefreshTable();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // New parameters from the parent must reach the screen; ShouldRender only skips no-op event re-renders.
        _needsRender = true;

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    public virtual async Task Refresh()
    {
        await RefreshTable();

        _needsRender = true;
        StateHasChanged();
    }

    protected virtual async Task RefreshTable()
    {
        await BuildCollection();
        await BuildContextMenu();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task BuildCollection()
    {
        try
        {
            if (FetchData != null)
            {
                var previousCollection = Collection;
                Collection = await FetchData.Invoke();
                KeepFilters(previousCollection);
                _needsRender = true;
            }

            _visibleColumnsCache = null;
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, "Failed to fetch data for grid");
        }
    }

    private protected string GetFilterText(string columnKey) => _filterTexts.GetValueOrDefault(columnKey, string.Empty);

    // Filters the fetched collection by what the boxes say, so that rows and boxes agree.
    private void KeepFilters(TableDataCollection? previousCollection)
    {
        if (Collection is null || Collection.Columns.Count == 0)
        {
            return;
        }

        // The columns with a filter box.
        var columns = EffectiveParameters.EnableFilters ? Collection.Columns.Where(c => c.Visible).ToList() : [];
        var texts = new Dictionary<string, string>();

        foreach (var column in columns)
        {
            if (_filterTexts.TryGetValue(column.Key, out var text))
            {
                texts[column.Key] = text;
                continue;
            }

            // A column built by hand gets a new key with each collection unless the app sets one; its title finds it.
            var previous = previousCollection?.Columns.FirstOrDefault(c =>
                c.Title == column.Title && _filterTexts.ContainsKey(c.Key) && columns.All(other => other.Key != c.Key));

            if (previous != null)
            {
                texts[column.Key] = _filterTexts[previous.Key];
            }
        }

        var page = Collection.CurrentPage;

        // A column that has no box anymore must not stay filtered, which it would in a collection fetched again.
        foreach (var columnKey in _filterTexts.Keys.Where(key => !texts.ContainsKey(key)))
        {
            Collection.SetColumnFilter(columnKey, string.Empty);
        }

        foreach (var (columnKey, text) in texts)
        {
            Collection.SetColumnFilter(columnKey, text);
        }

        _filterTexts = texts;
        // All texts are applied now, the pending ones too.
        _pendingFilters.Clear();

        // Filtering returns to page 1. Keep the collection's page, or its last page when the data no longer reaches it.
        Collection.CurrentPage = Math.Clamp(page, 1, Math.Max(Collection.TotalPages, 1));
    }

    // The texts that are formatted or passed on. A null or blank one falls back to the default, so nothing loses its name.
    private protected string GetRowCountText() => string.Format(CultureInfo.CurrentCulture,
        TextOrDefault(EffectiveParameters.RowCountFormat, _defaultParameters.RowCountFormat),
        Collection?.FirstRowIndex, Collection?.LastRowIndex, Collection?.TotalRows);

    private protected string GetFilterLabel(string columnTitle) => string.Format(CultureInfo.CurrentCulture,
        TextOrDefault(EffectiveParameters.FilterLabelFormat, _defaultParameters.FilterLabelFormat), columnTitle);

    private protected string LoadingLabel => TextOrDefault(EffectiveParameters.LoadingLabel, _defaultParameters.LoadingLabel);

    private static string TextOrDefault(string? text, string? fallback) => string.IsNullOrWhiteSpace(text) ? fallback! : text;

    protected virtual async Task BuildContextMenu()
    {
        if (ConstructContextMenu != null)
        {
            try
            {
                MainMenuItems = await ConstructContextMenu.Invoke();
            }
            catch (Exception ex)
            {
                Logger?.Error(ex, "Failed to construct main context menu.");
            }
        }
    }

    protected virtual string GetRowCss(MaviTableRow row) => string.Empty;

    protected virtual string GetCellTextCss(MaviTableColumn column) => string.Empty;

    protected virtual void SortByColumn(string columnKey)
    {
        Collection?.SortByColumn(columnKey);
        _needsRender = true;
    }

    protected virtual void GoToPage(int page)
    {
        if (Collection is null)
        {
            return;
        }

        var target = Math.Clamp(page, 1, Math.Max(Collection.TotalPages, 1));

        if (target != Collection.CurrentPage)
        {
            Collection.CurrentPage = target;
            _needsRender = true;
        }
    }

    private static readonly int[] STANDARD_PAGE_SIZES = [10, 25, 50, 100];

    // The sizes the rows-per-page list offers. The collection's own size is among them, or the list, which has no
    // option for it, would show another number.
    private protected IEnumerable<int> PageSizeOptions =>
        Collection is { PageSize: > 0 } collection
            ? STANDARD_PAGE_SIZES.Append(collection.PageSize).Distinct().Order()
            : STANDARD_PAGE_SIZES;

    protected virtual async Task UpdatePageSize(ChangeEventArgs e)
    {
        if (Collection == null)
        {
            return;
        }

        if (!int.TryParse(e?.Value?.ToString(), out var newSize))
        {
            return;
        }

        Collection.PageSize = newSize;
        Collection.CurrentPage = 1;
        _needsRender = true;
    }

    protected virtual async Task ContextMenuClick(MaviTableContextMenuItem? item)
    {
        if (OnMainContextMenuClick.HasDelegate)
        {
            await OnMainContextMenuClick.InvokeAsync(item);
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task RowClick(MaviTableRow row, MaviTableColumn column)
    {
        if (OnRowClick.HasDelegate)
        {
            await OnRowClick.InvokeAsync(new(row, column));
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task RowContextMenuItemClick(MouseEventArgs args, MaviTableRow row, MaviTableRowContextMenuItem? action)
    {
        if (OnRowContextMenuClick.HasDelegate)
        {
            await OnRowContextMenuClick.InvokeAsync(action);
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual void UpdateColumnFilter(string columnKey, ChangeEventArgs args)
    {
        if (_disposed)
        {
            return;
        }

        _filterTexts[columnKey] = args.Value?.ToString() ?? string.Empty;
        _pendingFilters.Add(columnKey);

        _filterDebounceTimer ??= Time.CreateTimer(_ => InvokeAsync(ApplyPendingFilters), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _filterDebounceTimer.Change(FILTER_DELAY, Timeout.InfiniteTimeSpan);

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    private void ApplyPendingFilters()
    {
        // The timer can fire while the table is disposed, or after a refresh has applied the texts.
        if (_disposed || _pendingFilters.Count == 0)
        {
            return;
        }

        foreach (var columnKey in _pendingFilters)
        {
            Collection?.SetColumnFilter(columnKey, GetFilterText(columnKey));
        }

        _pendingFilters.Clear();
        _needsRender = true;
        StateHasChanged();
    }

    protected string TrimCellValue(MaviTableCell? cell)
    {
        if (cell is null)
        {
            return string.Empty;
        }

        return EffectiveParameters.MaxCellCharsToDisplay > 0 ? cell.Value.TrimToLengthWithDots(EffectiveParameters.MaxCellCharsToDisplay) : cell.Value;
    }

    protected override bool ShouldRender()
    {
        if (_needsRender)
        {
            _needsRender = false;
            return true;
        }

        return false;
    }

    #region context menus

    // The main menu's items as its menu shows them.
    private protected static IReadOnlyList<MenuPopupItem> ToMenuItems(IEnumerable<MaviTableContextMenuItem> items) =>
        items.Select(item => new MenuPopupItem(item.Title ?? string.Empty) { Disabled = item.Disabled == true }).ToList();

    // A row's actions as its menu shows them.
    private protected static IReadOnlyList<MenuPopupItem> ToMenuItems(MaviTableRow row) =>
        row.ContextActions.Select(action => new MenuPopupItem(action.Title) { Disabled = action.Disabled }).ToList();

    // The main menu reports the item at that place in its list.
    private protected Task MainMenuItemChosen(int index) => ContextMenuClick(MainMenuItems?.ElementAtOrDefault(index));

    // A row's menu reports the action at that place in its list. A keyboard choice has no mouse, so the arguments are empty.
    private protected Task RowMenuItemChosen(MaviTableRow row, int index) =>
        RowContextMenuItemClick(new MouseEventArgs(), row, index < row.ContextActions.Count ? row.ContextActions[index] : null);

    // A row's menu opens above its button on the last rows of the page, where it would run past the table's bottom
    // edge: rows in the lower half of the page that have fewer rows below them than the menu has items.
    private protected static bool OpensRowMenuUpward(int rowIndex, int pageRowCount, int itemCount) =>
        rowIndex > pageRowCount / 2 && rowIndex >= pageRowCount - itemCount;

    #endregion

    #region dispose

    private bool _disposed;

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_disposed)
            {
                return;
            }

            // Set first, so that a timer that fires during the disposal does nothing.
            _disposed = true;

            if (_filterDebounceTimer != null)
            {
                await _filterDebounceTimer.DisposeAsync();
            }

            GC.SuppressFinalize(this);

            if (EnableLifeCycleLogging)
            {
                Logger?.LogDebugLifeCycle(Id, GetType());
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    #endregion
}