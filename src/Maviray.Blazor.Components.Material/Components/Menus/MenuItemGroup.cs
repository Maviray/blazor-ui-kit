namespace Maviray.Blazor.Components.Material.Components.Menus;

public class MenuItemGroup : MenuItemBase
{
    public bool Expanded { get; set; }
    public List<MenuItem> Items { get; set; } = [];

    public override void MarkActive(string? guid)
    {
        // The group's header only opens and closes it: looking inside changes no mark.
        if (Guid == guid)
        {
            Expanded = !Expanded;
            return;
        }

        // click on one of group sub-items
        if (Items.Any(x => x.Guid == guid))
        {
            Selected = true;
            Expanded = true;
        }
        else
        {
            Selected = false;
            Expanded = false;
        }

        foreach (var item in Items)
        {
            item.MarkActive(guid);
        }
    }
}