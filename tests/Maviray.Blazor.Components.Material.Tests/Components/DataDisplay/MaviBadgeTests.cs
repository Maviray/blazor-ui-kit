using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.DataDisplay;

namespace Maviray.Blazor.Components.Material.Tests.Components.DataDisplay;

public class MaviBadgeTests : ComponentTestBase
{
    [Fact]
    public void Badge_WithClickHandler_IsButton()
    {
        var clicks = 0;
        var cut = Render<MaviBadge>(p => p
            .Add(x => x.Icon, "lni lni-bell")
            .Add(x => x.Text, "3")
            .Add(x => x.OnClick, () => clicks++));

        cut.Find("button[type=button]").Click();

        clicks.Should().Be(1);
    }

    [Fact]
    public void Badge_WithoutClickHandler_IsSpan()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        cut.FindAll("button").Should().BeEmpty();
        cut.Find("*").TagName.Should().Be("SPAN");
    }

    [Fact]
    public void Badge_NameIncludesCount()
    {
        var cut = Render<MaviBadge>(p => p
            .Add(x => x.Icon, "lni lni-bell")
            .Add(x => x.Title, "Notifications")
            .Add(x => x.Text, "3"));

        Regex.Replace(cut.Find("*").TextContent, @"\s+", " ").Trim().Should().Be("Notifications 3");
        cut.FindAll("[aria-hidden=true]").Should().OnlyContain(e => !e.TextContent.Contains('3'));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Badge_ShowsItsTitleAsTooltip(bool clickable)
    {
        var cut = Render<MaviBadge>(p =>
        {
            p.Add(x => x.Icon, "lni lni-bell").Add(x => x.Title, "Notifications").Add(x => x.Text, "3");

            if (clickable)
            {
                p.Add(x => x.OnClick, () => { });
            }
        });

        var root = cut.Find("*");
        root.TagName.Should().Be(clickable ? "BUTTON" : "SPAN");
        root.GetAttribute("title").Should().Be("Notifications");
    }

    [Fact]
    public void Badge_WithoutTitle_HasNoTooltip()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        cut.Find("*").HasAttribute("title").Should().BeFalse();
    }

    [Fact]
    public void BadgeCount_IsTwelvePixelPill()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        var pill = cut.Find("span > span");
        pill.ClassList.Should().Contain(["text-xs", "font-semibold", "min-w-5", "h-5", "rounded-full"]);
    }

    [Fact]
    public void SmallBadge_HasASmallerCountPill()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3").Add(x => x.ElementSize, ElementSize.Small));

        cut.Find("span > span").ClassList.Should().Contain(["min-w-4", "h-4"]).And.NotContain("h-5");
    }

    // A pill laid over the badge would reach past it, onto whatever stands next to it, the further the longer the text.
    [Theory]
    [InlineData(ElementSize.Small)]
    [InlineData(ElementSize.Regular)]
    [InlineData(ElementSize.Large)]
    public void BadgeCount_TakesItsOwnRoom(ElementSize size)
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "999").Add(x => x.ElementSize, size));

        cut.Find("span > span").ClassList.Should().NotContain("absolute");
    }
}
