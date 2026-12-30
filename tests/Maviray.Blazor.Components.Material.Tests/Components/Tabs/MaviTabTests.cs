using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Tabs;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tabs;

/// <summary>A tab shows its title at every screen width, unless the app names the breakpoint it shows from.</summary>
public class MaviTabTests : ComponentTestBase
{
    [Theory]
    [InlineData(ElementSize.Small, "px-3")]
    [InlineData(ElementSize.Regular, "px-6")]
    [InlineData(ElementSize.Large, "px-8")]
    public void WithoutABreakpoint_TheTitleShowsAtEveryWidth(ElementSize size, string padding)
    {
        var context = new MaviTabContext { ElementSize = size };
        var cut = Render<MaviTab>(p => p
            .Add(x => x.Title, "Overview")
            .AddCascadingValue(context));

        var title = cut.Find("button span").ParentElement!;
        title.ClassList.Should().Contain("flex").And.NotContain("hidden");
        cut.Find("button").ClassList.Should().Contain(padding).And.NotContain(name => name.Contains(":px-"));
    }

    [Fact]
    public void WithABreakpoint_TheTitleShowsFromIt()
    {
        var cut = Render<MaviTab>(p => p
            .Add(x => x.Title, "Overview")
            .Add(x => x.ShowTitleOnBreakpoint, ScreenSizeBreakpoint.Medium));

        cut.Find("button span").ParentElement!.ClassList.Should().Contain(["hidden", "md:flex"]);
        cut.Find("button").ClassList.Should().Contain(["px-3", "md:px-6"]);
    }
}
