using System.Globalization;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     Writes and reads a date as its ISO 8601 week, such as 2026-W20. .NET has no format specifier for a week
///     number, so a Week field cannot use a format string.
/// </summary>
internal static class IsoWeekFormat
{
    private const int LENGTH = 8;

    public static string Format(DateTime date) =>
        string.Create(CultureInfo.InvariantCulture, $"{ISOWeek.GetYear(date):D4}-W{ISOWeek.GetWeekOfYear(date):D2}");

    /// <summary>
    ///     Reads "yyyy-Www" as the Monday of that week. False for other text and for a week the year does not have.
    /// </summary>
    public static bool TryParse(string text, out DateTime monday)
    {
        monday = default;

        if (text.Length != LENGTH || text[4] != '-' || text[5] is not ('W' or 'w')
            || !int.TryParse(text.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(text.AsSpan(6), NumberStyles.None, CultureInfo.InvariantCulture, out var week)
            || year < 1 || week < 1 || week > ISOWeek.GetWeeksInYear(year))
        {
            return false;
        }

        monday = ISOWeek.ToDateTime(year, week, DayOfWeek.Monday);
        return true;
    }
}
