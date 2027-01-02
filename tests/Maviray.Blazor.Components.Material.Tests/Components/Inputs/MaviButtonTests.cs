using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     Tests for the MaviButton component.
/// </summary>
public class MaviButtonTests : ComponentTestBase
{
    [Fact]
    public void IconFontGlyphs_AreHiddenFromAssistiveTechnology()
    {
        var cut = Render<MaviButton>(parameters => parameters
            .Add(p => p.Title, "Default")
            .Add(p => p.StartIcon, "lni lni-chevron-left")
            .Add(p => p.EndIcon, "lni lni-check-square-2"));

        cut.FindAll("button > i").Should().HaveCount(2)
            .And.OnlyContain(icon => icon.GetAttribute("aria-hidden") == "true");
    }

    [Fact]
    public void ChildContent_TakesThePlaceOfTheTitle_WhichStaysTheTooltip()
    {
        var button = Render<MaviButton>(parameters => parameters
            .Add(p => p.Title, "Save the draft")
            .Add(p => p.StartIcon, "lni lni-chevron-left")
            .AddChildContent("<b>Save</b>")).Find("button");

        button.TextContent.Trim().Should().Be("Save");
        button.Children.Select(child => child.LocalName).Should().Equal("i", "b");
        button.GetAttribute("title").Should().Be("Save the draft");
        button.HasAttribute("childcontent").Should().BeFalse();
    }

    [Fact]
    public async Task Spinner_ReplacesChildContent_WhileOnClickRuns()
    {
        var click = new TaskCompletionSource();
        var cut = Render<MaviButton>(parameters => parameters
            .Add(p => p.ShowSpinner, true)
            .Add(p => p.SpinnerText, "Saving")
            .Add(p => p.OnClick, _ => click.Task)
            .AddChildContent("Save"));

        var clicking = cut.Find("button").ClickAsync();

        await cut.WaitForAssertionAsync(() => cut.Find("button").TextContent.Trim().Should().Be("Saving"));

        click.SetResult();
        await clicking;

        await cut.WaitForAssertionAsync(() => cut.Find("button").TextContent.Trim().Should().Be("Save"));
    }

    [Theory]
    [InlineData(ButtonRole.Button, "button")]
    [InlineData(ButtonRole.Submit, "submit")]
    [InlineData(ButtonRole.Reset, "reset")]
    public void ButtonRole_SetsTheType_AndNoAriaRole(ButtonRole role, string type)
    {
        var button = Render<MaviButton>(parameters => parameters.Add(p => p.ButtonRole, role)).Find("button");

        button.GetAttribute("type").Should().Be(type);
        button.HasAttribute("role").Should().BeFalse();
    }
}
