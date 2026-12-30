namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleValueTests : SampleTestBase
{
    [Fact]
    public void Content_IsRendered() =>
        Render<SampleValue>(p => p.AddChildContent("Value: <strong>50</strong>")).MarkupMatches(
            "<div diff:ignoreAttributes>Value: <strong>50</strong></div>");

    [Fact]
    public void Value_IsMuted_AndCanWrap() =>
        Render<SampleValue>(p => p.AddChildContent("Value: 50")).Find("div").ClassList
            .Should().Contain(["mt-2", "break-words", "text-(--theme-default-text)"]);

    [Fact]
    public void Code_GetsItsLookFromTheLine() =>
        Render<SampleValue>(p => p.AddChildContent("Current value: <code>50</code>")).Find("div").ClassList
            .Should().Contain(["[&_code]:rounded", "[&_code]:bg-(--theme-table-header)"]);
}
