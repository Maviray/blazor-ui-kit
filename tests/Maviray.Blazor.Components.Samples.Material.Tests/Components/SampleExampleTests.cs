namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleExampleTests : SampleTestBase
{
    private const string LIVE = "<span id=\"live\">Live</span>";

    [Fact]
    public void WithoutCode_RendersNoCodeBlock() =>
        Render<SampleExample>(p => p.AddChildContent(LIVE)).FindAll("pre").Should().BeEmpty();

    [Fact]
    public void WithoutTitle_RendersNoHeading() =>
        Render<SampleExample>(p => p.AddChildContent(LIVE)).FindAll("h3").Should().BeEmpty();

    [Fact]
    public void TitleDescriptionAndCode_AreRendered()
    {
        var cut = Render<SampleExample>(p => p
            .Add(x => x.Title, "Disabled")
            .Add(x => x.Description, "Set `Disabled`")
            .Add(x => x.Code, "<A/>")
            .AddChildContent(LIVE));

        cut.Find("h3").TextContent.Should().Be("Disabled");
        cut.Find("p code").TextContent.Should().Be("Disabled");
        cut.Find("pre code").TextContent.Should().Be("<A/>");
        cut.Find("#live").TextContent.Should().Be("Live");
    }

    [Fact]
    public void Box_DoesNotClipItsContent()
    {
        var cut = Render<SampleExample>(p => p.Add(x => x.Code, "<A/>").AddChildContent(LIVE));

        for (var element = cut.Find("#live").ParentElement; element is not null; element = element.ParentElement)
        {
            // Without the variants, so that md:overflow-hidden counts as well.
            element.ClassList.Select(name => name[(name.LastIndexOf(':') + 1)..]).Should().NotContain(utility =>
                utility.StartsWith("overflow-") || utility.StartsWith("transform") ||
                utility.StartsWith("scale-") || utility.StartsWith("translate-"));
        }
    }

    [Fact]
    public void CodeBelowALiveExample_RoundsOnlyTheBottomCorners() =>
        Render<SampleExample>(p => p.Add(x => x.Code, "<A/>").AddChildContent(LIVE))
            .Find("pre").ClassList.Should().Contain("rounded-b-lg").And.NotContain("rounded-lg");

    [Fact]
    public void CodeWithoutALiveExample_RoundsAllCorners_AndDrawsOneBorder()
    {
        var cut = Render<SampleExample>(p => p.Add(x => x.Code, "<A/>"));

        cut.Find("pre").ClassList.Should().Contain("rounded-lg").And.NotContain("rounded-b-lg");
        cut.FindAll(".border").Should().ContainSingle();
    }

    [Fact]
    public void LongDescription_CanWrap() =>
        Render<SampleExample>(p => p.Add(x => x.Description, "Set `Disabled`"))
            .Find("p").ClassList.Should().Contain("break-words");
}
