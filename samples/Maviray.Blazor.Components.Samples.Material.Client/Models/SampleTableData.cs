using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Samples.Material.Client.Enums;

namespace Maviray.Blazor.Components.Samples.Material.Client.Models;

/// <summary>
///     The rows and the menu that the pages of both tables show.
/// </summary>
public static class SampleTableData
{
    private const int ENUM_MEMBERS = 11;

    public static TableDataCollection Create(int count, bool includeContextMenu = true) =>
        TableDataCollectionFactory.FromDataSource(Enumerable.Range(0, count).Select(index => CreateItem(index, includeContextMenu)).ToList());

    public static IEnumerable<MaviTableContextMenuItem> CreateMenu() =>
    [
        new() { Id = "export", Title = "Export to CSV" },
        new() { Id = "import", Title = "Import Data" },
        new() { Id = "refresh", Title = "Refresh Table" },
        new() { Id = "settings", Title = "Table Settings", Disabled = true }
    ];

    private static SampleTableCollectionItemModel CreateItem(int index, bool includeContextMenu) => new()
    {
        Id = index,
        Guid = Guid.NewGuid().ToString("N"),
        SampleEnum = (SampleEnum)new Random(index).Next(0, ENUM_MEMBERS),
        SampleBoolean = index % 2 == 0,
        SampleInteger = index,
        SampleString = $"Item {index}",
        SampleDecimal = index + 0.5m,
        SampleDouble = index + 0.5,
        SampleDateTime = DateTime.Now.AddDays(-index),
        ContextMenu = includeContextMenu ? CreateRowMenu() : []
    };

    private static IEnumerable<MaviTableRowContextMenuItem> CreateRowMenu() =>
    [
        new()
        {
            Id = 1,
            Key = "edit",
            Title = "Edit",
            Icon = "lni lni-file-pencil",
            ElementVariant = ElementVariant.Text,
            ThemeColorScheme = ThemeColorScheme.Primary,
            ElementSize = ElementSize.Small
        },
        new()
        {
            Id = 2,
            Key = "delete",
            Title = "Delete",
            Icon = "lni lni-trash-3",
            ElementVariant = ElementVariant.Text,
            ThemeColorScheme = ThemeColorScheme.Alert,
            ElementSize = ElementSize.Small
        },
        new()
        {
            Id = 3,
            Key = "details",
            Title = "Details",
            Icon = "lni lni-envelope-1",
            ElementVariant = ElementVariant.Text,
            ThemeColorScheme = ThemeColorScheme.Info,
            ElementSize = ElementSize.Small
        }
    ];
}
