using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Core.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public class TableColumnAttribute : Attribute
{
    private readonly string? _boolNegative; // resource key, e.g. nameof(SampleResources.No)
    private readonly string? _boolPositive; // resource key, e.g. nameof(SampleResources.Yes)
    private readonly HorizontalPosition? _horizontalTextAlignment;

    public int Sequence { get; init; }
    public bool IsNavigational { get; init; }
    public string DatTimeFormat { get; init; } = "dd.MM.yyyy";

    /// <summary>
    ///     How the column's title and cells are aligned. It reads <see cref="HorizontalPosition.Center" /> when it isn't
    ///     set; then <c>MaviCssGridTable</c> centres the column and <c>MaviInMemoryTable</c> leaves it at the left.
    /// </summary>
    public HorizontalPosition HorizontalTextAlignment
    {
        get => _horizontalTextAlignment ?? HorizontalPosition.Center;
        init => _horizontalTextAlignment = value;
    }

    /// <summary>Whether an alignment was set, which tells an unset column from a centred one.</summary>
    public bool IsHorizontalTextAlignmentSet => _horizontalTextAlignment.HasValue;

    public string BoolPositive => _boolPositive ?? string.Empty;

    public string BoolNegative => _boolNegative ?? string.Empty;

    // The text of a bool cell: the label given for the value, which may be empty, or "True" and "False" without one.
    internal string BoolText(bool value) => (value ? _boolPositive : _boolNegative) ?? value.ToString();

    public TableColumnAttribute(int sequence)
    {
        Sequence = sequence;
    }

    public TableColumnAttribute(int sequence, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        HorizontalTextAlignment = horizontalTextAlignment;
    }

    public TableColumnAttribute(int sequence, bool isNavigational)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
    }

    public TableColumnAttribute(int sequence, bool isNavigational, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
        HorizontalTextAlignment = horizontalTextAlignment;
    }

    public TableColumnAttribute(int sequence, string dateTimeFormat)
    {
        Sequence = sequence;
        DatTimeFormat = dateTimeFormat;
    }

    public TableColumnAttribute(int sequence, string dateTimeFormat, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        DatTimeFormat = dateTimeFormat;
        HorizontalTextAlignment = horizontalTextAlignment;
    }

    public TableColumnAttribute(int sequence, string dateTimeFormat, bool isNavigational)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
        DatTimeFormat = dateTimeFormat;
    }

    public TableColumnAttribute(int sequence, string dateTimeFormat, bool isNavigational, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
        DatTimeFormat = dateTimeFormat;
        HorizontalTextAlignment = horizontalTextAlignment;
    }

    public TableColumnAttribute(int sequence, string boolPositive, string boolNegative)
    {
        Sequence = sequence;
        _boolPositive = boolPositive;
        _boolNegative = boolNegative;
    }

    public TableColumnAttribute(int sequence, string boolPositive, string boolNegative, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        _boolPositive = boolPositive;
        _boolNegative = boolNegative;
        HorizontalTextAlignment = horizontalTextAlignment;
    }

    public TableColumnAttribute(int sequence, bool isNavigational, string boolPositive, string boolNegative)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
        _boolPositive = boolPositive;
        _boolNegative = boolNegative;
    }

    public TableColumnAttribute(int sequence, bool isNavigational, string boolPositive, string boolNegative, HorizontalPosition horizontalTextAlignment)
    {
        Sequence = sequence;
        IsNavigational = isNavigational;
        _boolPositive = boolPositive;
        _boolNegative = boolNegative;
        HorizontalTextAlignment = horizontalTextAlignment;
    }
}