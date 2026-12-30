using Maviray.Blazor.Components.Material.Components.Tabs;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tabs;

/// <summary>
///     A panel shows while its tab is selected. It follows the context it is given by itself, so the page doesn't have to
///     render again, and it doesn't matter whether the tab bar or the panel is rendered first, or by whom.
/// </summary>
public class MaviTabContentTests : ComponentTestBase
{
    public MaviTabContentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SharedContext_ShowsTheInitialPanelWithoutAnotherRender(bool contentFirst)
    {
        var context = new MaviTabContext();

        var cut = Render(builder =>
        {
            if (contentFirst)
            {
                Panels(builder, context);
                NavBar(builder, context);
            }
            else
            {
                NavBar(builder, context);
                Panels(builder, context);
            }
        });

        Shown(cut).Should().Equal("Panel A");
        cut.Find("[role=tabpanel]:not(.hidden)").Id.Should().Be("nav-panel-a");
        cut.Find("[role=tabpanel]:not(.hidden)").GetAttribute("aria-labelledby").Should().Be("nav-tab-a");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SharedContext_ClickSwitchesThePanelWithoutOnTabClick(bool contentFirst)
    {
        var context = new MaviTabContext();
        var cut = Render(builder =>
        {
            if (contentFirst) Panels(builder, context);
            NavBar(builder, context);
            if (!contentFirst) Panels(builder, context);
        });

        cut.Find("#nav-tab-b").Click();

        Shown(cut).Should().Equal("Panel B");
    }

    // The panel and the bar belong to different parents, so nothing renders the panel when the bar appears or changes.
    [Fact]
    public void SharedContext_PanelRenderedElsewhereBeforeTheBar_FollowsIt()
    {
        var context = new MaviTabContext();
        var panel = Render<MaviTabContent>(p => p
            .Add(x => x.BoundToTabId, "a")
            .Add(x => x.Context, context)
            .AddChildContent("Panel A"));
        var bar = Render(builder => NavBar(builder, context));

        panel.Find("[role=tabpanel]").ClassList.Should().NotContain("hidden");
        panel.Find("[role=tabpanel]").Id.Should().Be("nav-panel-a");

        bar.Find("#nav-tab-b").Click();

        panel.Find("[role=tabpanel]").ClassList.Should().Contain("hidden");
    }

    // The bar's context read from a component reference: once the panel has it, it follows the tabs by itself.
    [Fact]
    public void BarsOwnContext_PanelFollowsAClickWithoutAnotherRender()
    {
        var bar = Render<MaviTabNavBar>(p => p
            .Add(x => x.Id, "nav")
            .Add(x => x.InitialActiveTabId, "a")
            .Add(x => x.ChildContent, Tabs));
        var panel = Render<MaviTabContent>(p => p
            .Add(x => x.BoundToTabId, "b")
            .Add(x => x.Context, bar.Instance.Context));

        bar.Find("#nav-tab-b").Click();

        panel.Find("[role=tabpanel]").ClassList.Should().NotContain("hidden");
    }

    [Fact]
    public void AnotherContext_LeavesTheOldOne_AndDisposingLeavesTheNewOne()
    {
        var first = new MaviTabContext { SelectedTabId = "a" };
        var second = new MaviTabContext { SelectedTabId = "b" };
        var panel = Render<MaviTabContent>(p => p.Add(x => x.BoundToTabId, "a").Add(x => x.Context, first));

        panel.Render(p => p.Add(x => x.Context, second));

        EventSubscriptions.Count(first, nameof(MaviTabContext.OnTabClicked)).Should().Be(0);
        EventSubscriptions.Count(first, "Changed").Should().Be(0);
        EventSubscriptions.Count(second, nameof(MaviTabContext.OnTabClicked)).Should().Be(1);

        panel.Instance.Dispose();

        EventSubscriptions.Count(second, nameof(MaviTabContext.OnTabClicked)).Should().Be(0);
        EventSubscriptions.Count(second, "Changed").Should().Be(0);
    }

    [Fact]
    public void NavBar_GivenAnotherContext_MovesItsTabsAndItselfToIt()
    {
        var clicked = new List<string?>();
        var first = new MaviTabContext();
        var second = new MaviTabContext();
        var bar = Render<MaviTabNavBar>(p => p
            .Add(x => x.Id, "nav")
            .Add(x => x.Context, first)
            .Add(x => x.InitialActiveTabId, "a")
            .Add(x => x.OnTabClick, args => clicked.Add(args.ButtonId))
            .Add(x => x.ChildContent, Tabs));

        bar.Render(p => p.Add(x => x.Context, second));

        bar.Instance.Context.Should().BeSameAs(second);
        EventSubscriptions.Count(first, nameof(MaviTabContext.OnTabClicked)).Should().Be(0);
        bar.Find("#nav-tab-a").GetAttribute("tabindex").Should().Be("0");

        bar.Find("#nav-tab-a").KeyDown(Key.Right);

        clicked.Should().Equal("b");
        second.SelectedTabId.Should().Be("b");
        bar.Find("#nav-tab-b").GetAttribute("aria-selected").Should().Be("true");
        bar.Find("#nav-tab-b").GetAttribute("tabindex").Should().Be("0");
    }

    // The app owns a shared context, so it outlives the bar, and keeps the selection for the next one.
    [Fact]
    public async Task SharedContext_DisposedBarAndTabsLeaveIt()
    {
        var context = new MaviTabContext();
        Render(builder => NavBar(builder, context));

        await DisposeComponentsAsync();

        EventSubscriptions.Count(context, nameof(MaviTabContext.OnTabClicked)).Should().Be(0);
        context.SelectedTabId.Should().Be("a");
    }

    private static IEnumerable<string> Shown(IRenderedComponent<IComponent> cut) =>
        cut.FindAll("[role=tabpanel]:not(.hidden)").Select(panel => panel.TextContent.Trim());

    private static RenderFragment Tabs => builder =>
    {
        foreach (var id in new[] { "a", "b" })
        {
            builder.OpenComponent<MaviTab>(0);
            builder.SetKey(id);
            builder.AddAttribute(1, nameof(MaviTab.Id), id);
            builder.AddAttribute(2, nameof(MaviTab.Title), id.ToUpperInvariant());
            builder.CloseComponent();
        }
    };

    private static void NavBar(RenderTreeBuilder builder, MaviTabContext context)
    {
        builder.OpenComponent<MaviTabNavBar>(0);
        builder.AddAttribute(1, nameof(MaviTabNavBar.Id), "nav");
        builder.AddAttribute(2, nameof(MaviTabNavBar.Context), context);
        builder.AddAttribute(3, nameof(MaviTabNavBar.InitialActiveTabId), "a");
        builder.AddAttribute(4, nameof(MaviTabNavBar.ChildContent), Tabs);
        builder.CloseComponent();
    }

    private static void Panels(RenderTreeBuilder builder, MaviTabContext context)
    {
        foreach (var id in new[] { "a", "b" })
        {
            builder.OpenComponent<MaviTabContent>(10);
            builder.SetKey(id);
            builder.AddAttribute(11, nameof(MaviTabContent.BoundToTabId), id);
            builder.AddAttribute(12, nameof(MaviTabContent.Context), context);
            builder.AddAttribute(13, nameof(MaviTabContent.ChildContent),
                (RenderFragment)(content => content.AddContent(0, $"Panel {id.ToUpperInvariant()}")));
            builder.CloseComponent();
        }
    }
}
