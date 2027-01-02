using Maviray.Blazor.Components.Samples.Material.Client.Layout;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Layout;

public class MainLayoutTests : SampleTestBase
{
    // Hides the side menu below the md breakpoint only.
    private const string HIDDEN_ON_PHONES = "max-md:hidden!";

    private static readonly RenderFragment CONTENT = builder =>
    {
        builder.OpenComponent<SampleValue>(0);
        builder.CloseComponent();
    };

    [Fact]
    public void SideMenu_StartsHiddenOnPhones()
    {
        var cut = Render<MainLayout>();

        cut.Find("aside").ClassList.Should().Contain(HIDDEN_ON_PHONES);
        PhoneMenuButton(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void PhoneMenuButton_OpensAndClosesTheSideMenu()
    {
        var cut = Render<MainLayout>();

        PhoneMenuButton(cut).Click();

        cut.Find("aside").ClassList.Should().NotContain(HIDDEN_ON_PHONES);
        PhoneMenuButton(cut).GetAttribute("aria-expanded").Should().Be("true");

        PhoneMenuButton(cut).Click();

        cut.Find("aside").ClassList.Should().Contain(HIDDEN_ON_PHONES);
    }

    [Fact]
    public void Navigation_ClosesTheSideMenuOnPhones()
    {
        var cut = Render<MainLayout>();
        PhoneMenuButton(cut).Click();

        Services.GetRequiredService<NavigationManager>().NavigateTo("PageMaviBadge");

        cut.WaitForAssertion(() => cut.Find("aside").ClassList.Should().Contain(HIDDEN_ON_PHONES));
    }

    [Fact]
    public void ToggleButton_StillNarrowsTheSideMenu()
    {
        var cut = Render<MainLayout>();
        cut.Find("aside").ClassList.Should().Contain("w-64");

        cut.Find("#toggle-side-nav-bar").Click();

        cut.WaitForAssertion(() => cut.Find("aside").ClassList.Should().Contain("w-[64px]"));
        cut.Find("aside").ClassList.Should().Contain(HIDDEN_ON_PHONES);
    }

    // The content area scrolls, and only a new one starts at its top. What it holds is created anew with it.
    [Theory]
    [InlineData("PageMaviBadge", true)]
    [InlineData("?tab=2", false)]
    [InlineData("#colors", false)]
    public void Navigation_StartsANewContentAreaForAnotherPage(string uri, bool isNew)
    {
        var cut = Render<MainLayout>(p => p.Add(x => x.Body, CONTENT));
        var before = cut.FindComponent<SampleValue>().Instance;

        // The router passes the page to the layout after the address has changed.
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
        cut.Render(p => p.Add(x => x.Body, CONTENT));

        ReferenceEquals(cut.FindComponent<SampleValue>().Instance, before).Should().Be(!isNew);
    }

    [Fact]
    public void ClosingTheSideMenuOnNavigation_KeepsThePageUntilTheNextOneArrives()
    {
        var cut = Render<MainLayout>(p => p.Add(x => x.Body, CONTENT));
        var before = cut.FindComponent<SampleValue>().Instance;
        PhoneMenuButton(cut).Click();

        Services.GetRequiredService<NavigationManager>().NavigateTo("PageMaviBadge");

        cut.WaitForAssertion(() => cut.Find("aside").ClassList.Should().Contain(HIDDEN_ON_PHONES));
        cut.FindComponent<SampleValue>().Instance.Should().BeSameAs(before);
    }

    private static AngleSharp.Dom.IElement PhoneMenuButton(IRenderedComponent<MainLayout> cut) =>
        cut.Find("header button[aria-controls=side-menu]");
}
