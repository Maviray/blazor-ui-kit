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
}
