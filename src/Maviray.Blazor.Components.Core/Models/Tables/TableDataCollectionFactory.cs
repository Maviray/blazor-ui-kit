using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;
using Maviray.Blazor.Components.Core.Attributes;

namespace Maviray.Blazor.Components.Core.Models.Tables;

// ReSharper disable once ConvertToStaticClass - public: an app may create or derive from it
public class TableDataCollectionFactory
{
    private static readonly ConcurrentDictionary<Enum, string> EnumDisplayNames = new();

    // The annotation tells the trimmer to keep T's public properties, which become the table's columns.
    public static TableDataCollection FromDataSource<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(IEnumerable<T> items)
        where T : ITableDataItem
    {
        var type = typeof(T);
        var properties = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetCustomAttribute<TableColumnAttribute>() != null)
            .Select(property => new
            {
                Property = property,
                Display = property.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? property.Name,
                Attribute = property.GetCustomAttribute<TableColumnAttribute>()!,
                ColumnType = MaviTableColumn.InferColumnType(property.PropertyType)
            })
            .OrderBy(p => p.Attribute.Sequence)
            .ToList();

        var columns = properties.Select(property =>
        {
            var column = new MaviTableColumn
            {
                Metadata = property.Attribute,
                Key = property.Property.Name,
                Title = property.Display,
                Sequence = property.Attribute.Sequence,
                Visible = true,
                DataType = property.Property.PropertyType,
                IsNavigational = property.Attribute.IsNavigational
            };

            // Only a set alignment is copied, so that the column stays unset too.
            if (property.Attribute.IsHorizontalTextAlignmentSet)
            {
                column.HorizontalTextAlignment = property.Attribute.HorizontalTextAlignment;
            }

            return column;
        }).ToList();

        var rows = new List<MaviTableRow>();
        var idCounter = 1;

        foreach (var item in items)
        {
            var cells = new List<MaviTableCell>();

            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
            foreach (var prop in properties)
            {
                var raw = prop.Property.GetValue(item);
                var valueStr = FormatValue(raw, prop.Attribute, prop.Property.PropertyType);

                cells.Add(new()
                {
                    ColumnKey = prop.Property.Name,
                    Value = valueStr,
                    ColumnType = prop.ColumnType,
                    OriginalValue = raw
                });
            }

            rows.Add(new()
            {
                Id = idCounter++,
                Guid = Guid.NewGuid().ToString(),
                DataItemId = item.Id,
                DataItemGuid = item.Guid,
                Cells = cells,
                ContextActions = item.ContextMenu.Select(action => action.CopyForRow(item.Id, item.Guid)).ToList()
            });
        }

        return new()
        {
            Columns = columns,
            Rows = rows
        };
    }

    private static string FormatValue(object? raw, TableColumnAttribute attr, Type type)
    {
        if (raw == null)
        {
            return string.Empty;
        }

        if (type == typeof(bool) || type == typeof(bool?))
        {
            return attr.BoolText((bool)raw);
        }

        if (type == typeof(DateTime) || type == typeof(DateTime?))
        {
            return ((DateTime)raw).ToString(attr.DatTimeFormat, CultureInfo.CurrentCulture);
        }

        // A boxed nullable enum is the enum itself, so this covers both.
        if (raw is Enum enumValue)
        {
            return GetEnumDisplayName(enumValue);
        }

        return raw.ToString() ?? string.Empty;
    }

    private static string GetEnumDisplayName(Enum value) =>
        EnumDisplayNames.GetOrAdd(value, static v =>
        {
            var name = v.ToString();
            var member = v.GetType().GetField(name, BindingFlags.Public | BindingFlags.Static);

            return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? name;
        });

    public static string ExportToCsv(TableDataCollection grid)
    {
        ArgumentNullException.ThrowIfNull(grid.Columns, nameof(grid.Columns));

        var columns = grid.Columns
            .Where(c => c.Visible)
            .OrderBy(c => c.Sequence)
            .ToList();

        // Prepare CSV header
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(",", columns.Select(c => CsvEscape(c.Title))));

        // Prepare CSV rows
        foreach (var row in grid.Rows)
        {
            var line = new List<string>();

            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
            foreach (var col in columns)
            {
                // Find cell for this column
                var cell = row.GetCell(col.Key);
                var val = cell?.Value ?? string.Empty;
                line.Add(CsvEscape(val));
            }

            csv.AppendLine(string.Join(",", line));
        }

        return csv.ToString();
    }

    // Escapes CSV value: quotes if needed, doubles internal quotes
    private static string CsvEscape(string value)
    {
        // ReSharper disable once InvertIf
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            value = value.Replace("\"", "\"\"");
            return $"\"{value}\"";
        }

        return value;
    }
}