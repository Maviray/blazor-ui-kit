namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SampleCodeTests : SampleTestBase
{
    [Theory]
    [InlineData("\n<A\n    B=\"1\"/>\n")]
    [InlineData("\r\n<A\r\n    B=\"1\"/>\r\n")]
    public void Code_KeepsItsLines_WhateverTheLineEndings(string code) =>
        Render<SampleCode>(p => p.Add(x => x.Code, code)).Find("pre code").TextContent
            .Should().Be("<A\n    B=\"1\"/>");

    [Fact]
    public void BlankLinesAtBothEnds_AreTrimmed_AndTheIndentationStays() =>
        Render<SampleCode>(p => p.Add(x => x.Code, "  \n\n    <A/>\n\n    <B/>\n    \n")).Find("pre code").TextContent
            .Should().Be("    <A/>\n\n    <B/>");

    [Fact]
    public void LongLines_ScrollInsideTheBlock() =>
        Render<SampleCode>(p => p.Add(x => x.Code, "<A/>")).Find("pre").ClassList.Should().Contain("overflow-x-auto");

    [Fact]
    public void Attached_DropsItsBorderAndTopCorners()
    {
        var alone = Render<SampleCode>(p => p.Add(x => x.Code, "<A/>")).Find("pre");
        var attached = Render<SampleCode>(p => p.Add(x => x.Code, "<A/>").Add(x => x.Attached, true)).Find("pre");

        alone.ClassList.Should().Contain(["border", "rounded-lg"]);
        attached.ClassList.Should().NotContain(["border", "rounded-lg"]).And.Contain("rounded-b-lg");
    }
}
