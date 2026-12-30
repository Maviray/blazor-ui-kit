namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleTextTests : SampleTestBase
{
    [Fact]
    public void Backticks_BecomeCode() =>
        Render<SampleText>(p => p.Add(x => x.Text, "Leave `Value` unset")).Markup
            .Should().Contain("<code").And.Contain(">Value</code>").And.NotContain("`");

    [Fact]
    public void TextAroundCode_KeepsItsSpacing()
    {
        var cut = Render<SampleText>(p => p.Add(x => x.Text, "`A` and `B` differ"));

        cut.Nodes.Select(node => node.TextContent).Should().Equal("A", " and ", "B", " differ");
        cut.FindAll("code").Select(code => code.TextContent).Should().Equal("A", "B");
    }

    [Theory]
    [InlineData("a ` b", 0)]
    [InlineData("`a` ` b", 1)]
    public void UnpairedBacktick_StaysText(string text, int codeElements)
    {
        var cut = Render<SampleText>(p => p.Add(x => x.Text, text));

        cut.FindAll("code").Should().HaveCount(codeElements);
        string.Concat(cut.Nodes.Select(node => node.TextContent)).Should().EndWith("` b");
    }

    [Fact]
    public void Markup_IsEncoded()
    {
        var cut = Render<SampleText>(p => p.Add(x => x.Text, "`<b>`"));

        cut.Find("code").TextContent.Should().Be("<b>");
        cut.FindAll("b").Should().BeEmpty();
    }

    [Fact]
    public void WithoutText_RendersNothing() => Render<SampleText>().Markup.Should().BeEmpty();
}
