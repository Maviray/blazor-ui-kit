namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     What the pages of both tables show: the tables take the same data and work the same from the keyboard.
/// </summary>
public static class SharedTableDocs
{
    public const string DATA_MODEL_CODE = """
        @using System.ComponentModel.DataAnnotations
        @using Maviray.Blazor.Components.Core.Attributes
        @using Maviray.Blazor.Components.Core.Models.Tables

        @code {
            public class Product : ITableDataItem
            {
                public int Id { get; set; }
                public string? Guid { get; set; }

                [Display(Name = "Product Name")]
                [TableColumn(1)]
                public string? Name { get; set; }

                [Display(Name = "Delivery day")]
                [TableColumn(2)]
                public DayOfWeek DeliveryDay { get; set; }

                [Display(Name = "In Stock")]
                [TableColumn(3, "Positive", "Negative")]
                public bool? InStock { get; set; }

                [Display(Name = "Quantity")]
                [TableColumn(4)]
                public int? Quantity { get; set; }

                [Display(Name = "Price")]
                [TableColumn(5)]
                public decimal? Price { get; set; }

                [Display(Name = "Last Updated")]
                [TableColumn(6, "dd.MM.yyyy")]
                public DateTime? Updated { get; set; }

                // The actions of the item's row. FromDataSource gives each row its own copy, with the item's Id as
                // RowId and its Guid as RowGuid where you set none.
                public IEnumerable<MaviTableRowContextMenuItem> ContextMenu { get; set; } = [];
            }

            private readonly List<Product> _products = [];

            private Task<TableDataCollection> FetchData() =>
                Task.FromResult(TableDataCollectionFactory.FromDataSource(_products));
        }
        """;

    public static readonly IReadOnlyList<string> KEYBOARD_NOTES =
    [
        "A column title is a button: Enter or Space sorts by it, and again reverses the order. The header reports the order to screen readers.",
        "Each filter box is named after its column. With `OnRowClick`, each cell is a button.",
        "The paging buttons are named by the `GoTo` texts of `TableParameters`.",
        "The table's menu and each row's menu open with Enter, Space or Down on the first item, and with Up on the last.",
        "Down and Up cycle through the items, Home and End go to the first and last, and Enter or Space chooses.",
        "Escape closes a menu and returns to its button."
    ];
}
