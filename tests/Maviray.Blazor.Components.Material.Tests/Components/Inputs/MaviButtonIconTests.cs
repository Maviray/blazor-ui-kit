using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     Rendering tests for MaviButtonIcon component.
/// </summary>
public class MaviButtonIconTests : ComponentTestBase
{
    [Fact]
    public void Renders_Icon_AsCenteredFlexContainer()
    {
        // Icon fonts such as Lineicons set their font only on the ::before glyph, so a plain <i> would
        // place the glyph on the button text font's baseline, visibly above the circle's center.
        var cut = Render<MaviButtonIcon>(parameters => parameters
            .Add(p => p.Icon, "lni lni-alarm-1"));

        var icon = cut.Find("button > i");

        icon.ClassList.Should().Contain(new[] { "lni", "lni-alarm-1", "inline-flex", "items-center", "justify-center" });
    }

    [Fact]
    public void IconFontGlyph_IsHiddenFromAssistiveTechnology()
    {
        var cut = Render<MaviButtonIcon>(parameters => parameters
            .Add(p => p.Icon, "lni lni-alarm-1")
            .Add(p => p.Title, "Like"));

        cut.Find("button > i").GetAttribute("aria-hidden").Should().Be("true");
    }

    // Without pointer events a control shows neither its tooltip nor its not-allowed cursor.
    [Fact]
    public void DisabledButton_StillTakesThePointer()
    {
        var classes = Render<MaviButtonIcon>(parameters => parameters.Add(p => p.Disabled, true)).Find("button").ClassList;

        classes.Should().Contain("cursor-not-allowed").And.NotContain("pointer-events-none");
    }

    [Theory]
    [InlineData(ButtonRole.Button, "button")]
    [InlineData(ButtonRole.Submit, "submit")]
    [InlineData(ButtonRole.Reset, "reset")]
    public void ButtonRole_SetsTheType_AndNoAriaRole(ButtonRole role, string type)
    {
        var button = Render<MaviButtonIcon>(parameters => parameters.Add(p => p.ButtonRole, role)).Find("button");

        button.GetAttribute("type").Should().Be(type);
        button.HasAttribute("role").Should().BeFalse();
    }
}
