using System.Globalization;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Samples.Material.Client.Services;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Services;

public class SampleMenuTests
{
    [Fact]
    public async Task GroupBadge_IsTheNumberOfItsPages()
    {
        var groups = (await new SampleCircuitStateService().GetMenuItems()).OfType<MenuItemGroup>().ToList();

        groups.Should().NotBeEmpty();
        groups.Should().AllSatisfy(group =>
            group.BadgeText.Should().Be(group.Items.Count.ToString(CultureInfo.InvariantCulture), group.Title));
    }
}
