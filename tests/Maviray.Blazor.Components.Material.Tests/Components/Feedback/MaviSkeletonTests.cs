using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class MaviSkeletonTests : ComponentTestBase
{
    [Fact]
    public void FullWidthLines_KeepTheLastLinesWidth()
    {
        var cut = Render<MaviSkeleton>(p => p.Add(x => x.Lines, 3).Add(x => x.FullWidth, true).Add(x => x.LastLineWidth, "30%"));

        cut.FindAll("div > div").Select(line => line.GetAttribute("style")!.Split(';')[0])
            .Should().Equal("width:100%", "width:100%", "width:30%");
    }

    // An avatar beside a full-width line in a flex row would otherwise be squeezed to an oval.
    [Fact]
    public void Circle_DoesNotShrinkInAFlexRow()
    {
        Render<MaviSkeleton>(p => p.Add(x => x.Variant, SkeletonVariant.Circular))
            .Find("div").ClassList.Should().Contain("shrink-0");
        Render<MaviSkeleton>(p => p.Add(x => x.Variant, SkeletonVariant.Text))
            .Find("div").ClassList.Should().NotContain("shrink-0", "a line gives way to what stands beside it");
    }

    // A block has nothing to read out: the loading area that holds it says once that it is loading.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Skeleton_IsHiddenFromAssistiveTechnology_AndIsNoLiveRegion(int lines)
    {
        var root = Render<MaviSkeleton>(p => p.Add(x => x.Lines, lines)).Find("div");

        root.GetAttribute("aria-hidden").Should().Be("true");
        root.HasAttribute("role").Should().BeFalse();
        root.HasAttribute("aria-live").Should().BeFalse();
        root.HasAttribute("aria-busy").Should().BeFalse();
    }

    [Fact]
    public void Skeleton_PutsIdTitleAndOtherAttributesOnItsRoot()
    {
        var root = Render<MaviSkeleton>(p => p
                .Add(x => x.Id, "row")
                .Add(x => x.Title, "Orders")
                .Add(x => x.Class, "mx-auto")
                .Add(x => x.Style, "margin: 4px;")
                .AddUnmatched("data-testid", "skeleton")
                .AddUnmatched("aria-label", "Loading orders"))
            .Find("div");

        root.Id.Should().Be("row");
        root.GetAttribute("title").Should().Be("Orders");
        root.ClassList.Should().Contain("mx-auto");
        root.GetAttribute("style").Should().Contain("margin: 4px");
        root.GetAttribute("data-testid").Should().Be("skeleton");
        root.GetAttribute("aria-label").Should().Be("Loading orders");
    }

    // An app that wants a block to be read can say so itself.
    [Fact]
    public void Skeleton_AppsAttribute_WinsOverItsOwn()
    {
        var root = Render<MaviSkeleton>(p => p.AddUnmatched("aria-hidden", "false")).Find("div");

        root.GetAttribute("aria-hidden").Should().Be("false");
    }
}
