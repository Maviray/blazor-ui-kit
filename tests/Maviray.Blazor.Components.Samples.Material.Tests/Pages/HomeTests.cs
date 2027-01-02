using System.Reflection;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Samples.Material.Client.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

/// <summary>
///     The home page is the index of the demo pages. It takes them from the side menu.
/// </summary>
public class HomeTests : SampleTestBase
{
    private const string INDEX = "nav[aria-label='Demo pages']";

    [Fact]
    public void Index_LinksToEveryDemoPage()
    {
        var routes = typeof(SamplePageBase).Assembly.GetTypes()
            .Where(type => type != typeof(Home) && type != typeof(NotFound))
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
            .Select(route => route.Template.TrimStart('/'));

        var links = Render<Home>().FindAll($"{INDEX} a").Select(link => link.GetAttribute("href"));

        links.Should().BeEquivalentTo(routes);
    }

    [Fact]
    public async Task Index_HasTheGroupsOfTheMenu()
    {
        var groups = (await Services.GetRequiredService<ICircuitStateService>().GetMenuItems()).OfType<MenuItemGroup>().ToList();

        var cut = Render<Home>();

        cut.FindAll($"{INDEX} h3").Select(heading => heading.TextContent).Should().Equal(groups.Select(group => group.Title));
        cut.FindAll($"{INDEX} ul").Select(list => list.QuerySelectorAll("a").Select(link => link.TextContent.Trim()))
            .Should().BeEquivalentTo(groups.Select(group => group.Items.Select(item => item.Title)), options => options.WithStrictOrdering());
    }
}
