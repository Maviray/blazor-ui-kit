using Maviray.Blazor.Components.Material.Components.Surfaces;

namespace Maviray.Blazor.Components.Material.Tests.Components.Surfaces;

public class MaviAccordionTests : ComponentTestBase
{
    [Fact]
    public void HeaderButton_SaysWhetherItsSectionIsOpen()
    {
        var cut = Render<MaviAccordion>(p => p.AddChildContent<MaviAccordionItem>(item => item.Add(x => x.Title, "General")));

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");

        cut.Find("button").Click();

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");

        cut.Find("button").Click();

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }
}
