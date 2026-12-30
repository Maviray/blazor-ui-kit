using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Core.Models.Tables;

public class MaviTableRowContextMenuItem
{
    /// <summary>
    ///     Names the action's row. When it is 0, <see cref="TableDataCollectionFactory" /> gives the table's copy of the
    ///     action the data item's <see cref="ITableDataItem.Id" />.
    /// </summary>
    public int RowId { get; set; }

    /// <summary>
    ///     Names the action's row. When it is empty, <see cref="TableDataCollectionFactory" /> gives the table's copy of
    ///     the action the data item's <see cref="ITableDataItem.Guid" />.
    /// </summary>
    public string? RowGuid { get; set; }

    public int Id { get; set; }
    public string? Guid { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public bool Disabled { get; set; }

    public ElementVariant ElementVariant { get; set; }
    public ThemeColorScheme ThemeColorScheme { get; set; }
    public ElementSize ElementSize { get; set; }

    // A copy for one row: an app may share one action between rows. Member-wise, so an app's own action type and its
    // properties are kept.
    internal MaviTableRowContextMenuItem CopyForRow(int rowId, string? rowGuid)
    {
        var copy = (MaviTableRowContextMenuItem)MemberwiseClone();

        if (copy.RowId == 0)
        {
            copy.RowId = rowId;
        }

        if (string.IsNullOrEmpty(copy.RowGuid))
        {
            copy.RowGuid = rowGuid;
        }

        return copy;
    }
}