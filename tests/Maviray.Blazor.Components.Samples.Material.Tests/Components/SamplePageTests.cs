using Microsoft.AspNetCore.Components.Web;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SamplePageTests : SampleTestBase
{
    [Fact]
    public void Page_HasOneTitle() =>
        Render<SamplePage>(p => p.Add(x => x.Title, "MaviBadge"))
            .FindAll("h1").Should().ContainSingle().Which.TextContent.Should().Be("MaviBadge");

    [Fact]
    public void BrowserTitle_IsTheSameText()
    {
        var pageTitle = Render<SamplePage>(p => p.Add(x => x.Title, "MaviBadge")).FindComponent<PageTitle>();

        Render(pageTitle.Instance.ChildContent!).Markup.Should().Be("MaviBadge");
    }

    [Fact]
    public void LongTitle_CanWrap() =>
        Render<SamplePage>(p => p.Add(x => x.Title, "MaviInMemoryTable"))
            .Find("h1").ClassList.Should().Contain("break-words");

    [Fact]
    public void IntroAndContent_AreRendered()
    {
        var cut = Render<SamplePage>(p => p
            .Add(x => x.Title, "MaviBadge")
            .Add(x => x.Intro, "A `Text` badge")
            .AddChildContent("<span id=\"live\">Live</span>"));

        cut.Find("p code").TextContent.Should().Be("Text");
        cut.Find("#live").TextContent.Should().Be("Live");
    }

    [Fact]
    public void LongIntro_CanWrap() =>
        Render<SamplePage>(p => p.Add(x => x.Title, "MaviBadge").Add(x => x.Intro, "A badge"))
            .Find("p").ClassList.Should().Contain("break-words");
}
