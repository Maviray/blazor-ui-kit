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
