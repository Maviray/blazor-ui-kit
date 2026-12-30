using Maviray.Blazor.Components.Core.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     Tests for the MaviLink component.
/// </summary>
public class MaviLinkTests : ComponentTestBase
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void LinkToTheCurrentPage_IsMarkedAsActive()
    {
        Navigation.NavigateTo("reports");

        var link = Render<MaviLink>(parameters => parameters.Add(p => p.Href, "reports")).Find("a");

        link.ClassList.Should().Contain("active");
        link.GetAttribute("aria-current").Should().Be("page");
    }

    [Fact]
    public void LinkToAnotherPage_IsNotMarked()
    {
        Navigation.NavigateTo("reports");

        var link = Render<MaviLink>(parameters => parameters.Add(p => p.Href, "settings")).Find("a");

        link.ClassList.Should().NotContain("active");
        link.HasAttribute("aria-current").Should().BeFalse();
    }

    [Theory]
    [InlineData(NavLinkMatch.Prefix, true)]
    [InlineData(NavLinkMatch.All, false)]
    public void ActiveClassAndMatch_AreUsed(NavLinkMatch match, bool active)
    {
        Navigation.NavigateTo("reports/monthly");

        var link = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.ActiveClass, "is-here")
            .Add(p => p.Match, match)).Find("a");

        link.ClassList.Contains("is-here").Should().Be(active);
        link.HasAttribute("aria-current").Should().Be(active);
    }

    // An empty address is the start of every page, and also what a link with only an OnClick has.
    [Theory]
    [InlineData(NavLinkMatch.Prefix, "reports", false)]
    [InlineData(NavLinkMatch.Prefix, "", false)]
    [InlineData(NavLinkMatch.All, "reports", false)]
    [InlineData(NavLinkMatch.All, "", true)]
    public void EmptyHref_IsTheCurrentPage_OnlyWhenItIsMatchedWhole(NavLinkMatch match, string page, bool active)
    {
        Navigation.NavigateTo(page);

        var link = Render<MaviLink>(parameters => parameters.Add(p => p.Match, match)).Find("a");

        link.HasAttribute("aria-current").Should().Be(active);
    }

    [Fact]
    public void Mark_FollowsNavigation()
    {
        var cut = Render<MaviLink>(parameters => parameters.Add(p => p.Href, "reports"));

        Navigation.NavigateTo("reports");

        cut.WaitForAssertion(() => cut.Find("a").GetAttribute("aria-current").Should().Be("page"));

        Navigation.NavigateTo("settings");

        cut.WaitForAssertion(() => cut.Find("a").HasAttribute("aria-current").Should().BeFalse());
    }

    [Fact]
    public void OwnAriaCurrent_StaysOnALinkThatIsNotActive()
    {
        var link = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "step-2")
            .AddUnmatched("aria-current", "step")).Find("a");

        link.GetAttribute("aria-current").Should().Be("step");
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, null)]
    public void DisabledState_IsAnnounced(bool disabled, string? expected)
    {
        var link = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.Disabled, disabled)).Find("a");

        link.GetAttribute("aria-disabled").Should().Be(expected);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void Click_RunsOnClick_OnlyWhileEnabled(bool disabled, int expected)
    {
        var clicks = 0;
        var cut = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.Disabled, disabled)
            .Add(p => p.OnClick, _ => clicks++));

        cut.Find("a").Click();

        clicks.Should().Be(expected);
    }

    // Without pointer events a control shows neither its tooltip nor its not-allowed cursor.
    [Theory]
    [InlineData(ElementVariant.Filled)]
    [InlineData(ElementVariant.Outlined)]
    [InlineData(ElementVariant.Text)]
    public void DisabledLink_TakesThePointer_WithoutReactingToIt(ElementVariant variant)
    {
        var classes = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.ElementVariant, variant)
            .Add(p => p.Disabled, true)).Find("a").ClassList;

        classes.Should().Contain("cursor-not-allowed").And.NotContain("pointer-events-none");
        classes.Should().NotContain(name => name.StartsWith("hover:", StringComparison.Ordinal));
    }

    // Without an address there is nothing to open: not by a click, a middle click, dragging or the context menu.
    [Theory]
    [InlineData(true, null, "link")]
    [InlineData(false, "reports", null)]
    public void DisabledLink_HasNoAddress_ButStaysALink(bool disabled, string? href, string? role)
    {
        var link = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.Disabled, disabled)).Find("a");

        link.GetAttribute("href").Should().Be(href);
        link.GetAttribute("role").Should().Be(role);
    }

    [Fact]
    public void ChildContent_FollowsTheLabel()
    {
        var link = Render<MaviLink>(parameters => parameters
            .Add(p => p.Href, "reports")
            .Add(p => p.Label, "Reports")
            .AddChildContent("<em>new</em>")).Find("a");

        link.TextContent.Should().ContainAll("Reports", "new");
        link.Children.Select(child => child.LocalName).Should().Equal("span", "em");
    }
}
