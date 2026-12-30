using Maviray.Blazor.Components.Samples.Material.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Layout;

public class MainLayoutTests : SampleTestBase
{
    // Hides the side menu below the md breakpoint only.
    private const string HIDDEN_ON_PHONES = "max-md:hidden!";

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

    private static AngleSharp.Dom.IElement PhoneMenuButton(IRenderedComponent<MainLayout> cut) =>
        cut.Find("header button[aria-controls=side-menu]");
}
