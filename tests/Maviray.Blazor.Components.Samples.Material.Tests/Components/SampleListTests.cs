namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleListTests : SampleTestBase
{
    private static readonly string[] ITEMS = ["Tab moves to it.", "`Label` names it."];

    [Fact]
    public void Items_AreListItems_InTheirOrder() =>
        Render<SampleList>(p => p.Add(x => x.Items, ITEMS)).FindAll("ul > li").Select(item => item.TextContent)
            .Should().Equal("Tab moves to it.", "Label names it.");

    [Fact]
    public void Backticks_BecomeCode() =>
        Render<SampleList>(p => p.Add(x => x.Items, ITEMS)).Find("li code").TextContent.Should().Be("Label");

    [Fact]
    public void List_ShowsBullets_AndCanWrap() =>
        Render<SampleList>(p => p.Add(x => x.Items, ITEMS)).Find("ul").ClassList
            .Should().Contain(["list-disc", "break-words"]);
}
