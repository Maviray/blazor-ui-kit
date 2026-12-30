using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Samples.Material.Client.Services;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

public class LineIconTests
{
    private static readonly Regex ICON_NAME = new(@"\blni-[a-z0-9-]*[a-z0-9]");

    [Theory]
    [InlineData("Pages")]
    [InlineData("Layout")]
    public void IconsInMarkup_AreInTheFont(string folder)
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), "*.razor", SearchOption.AllDirectories);

        files.Should().NotBeEmpty();
        files.SelectMany(file => ICON_NAME.Matches(File.ReadAllText(file)).Select(name => $"{Path.GetFileName(file)}: {name.Value}"))
            .Where(use => !LineIconNames.All.Contains(use.Split(' ')[1]))
            .Distinct().Should().BeEmpty();
    }

    [Fact]
    public async Task IconsInTheSideMenu_AreInTheFont()
    {
        var items = (await new SampleCircuitStateService().GetMenuItems()).ToList();
        var icons = items.Concat(items.OfType<MenuItemGroup>().SelectMany(group => group.Items)).Select(item => item.Icon ?? string.Empty);

        icons.SelectMany(icon => ICON_NAME.Matches(icon)).Select(name => name.Value)
            .Except(LineIconNames.All).Should().BeEmpty();
    }
}
