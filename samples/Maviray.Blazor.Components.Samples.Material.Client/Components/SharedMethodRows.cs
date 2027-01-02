namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     The columns of a methods table, and the rows of the methods that every text-style input or both tables have.
/// </summary>
public static class SharedMethodRows
{
    public static readonly IReadOnlyList<string> COLUMNS = ["Method", "Description"];

    public static readonly IReadOnlyList<string> SET_ERROR =
    [
        "`void SetError(string message)`",
        "Marks the input invalid with this message, until the user next commits a value, you call `ClearError`, or " +
        "the input is disabled or read-only. Setting the bound value in code doesn't clear it. It does nothing outside an `EditForm`."
    ];

    public static readonly IReadOnlyList<string> CLEAR_ERROR = ["`void ClearError()`", "Removes the error that `SetError` set."];

    public static readonly IReadOnlyList<string> REFRESH_TABLE =
    [
        "`Task Refresh()`",
        "Calls `FetchData` and `ConstructContextMenu` again. The text in the filter boxes stays and filters the new rows. " +
        "The page, page size and sort belong to the collection, so a new one starts fresh; a page past the last one shows the last."
    ];
}
