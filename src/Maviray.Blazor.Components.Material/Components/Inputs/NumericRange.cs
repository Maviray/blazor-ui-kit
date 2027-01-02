using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The limits a <see cref="RangeAttribute" /> sets on a model property. They are kept outside the generic number
///     input, so all its value types share one cache.
/// </summary>
internal static class NumericRange
{
    private static readonly ConcurrentDictionary<PropertyInfo, (decimal? Min, decimal? Max)> ByProperty = new();

    /// <summary>The limits of <paramref name="property" />, read once; null for a limit it doesn't have.</summary>
    public static (decimal? Min, decimal? Max) For(PropertyInfo property) => ByProperty.GetOrAdd(property, static p => Read(p));

    private static (decimal? Min, decimal? Max) Read(PropertyInfo property)
    {
        var range = property.GetCustomAttribute<RangeAttribute>();

        return (
            range is null ? null : NumericValueConverter.ToRangeLimit(range.Minimum, range.ParseLimitsInInvariantCulture),
            range is null ? null : NumericValueConverter.ToRangeLimit(range.Maximum, range.ParseLimitsInInvariantCulture));
    }
}
