using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Buttons;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     Tests for the MaviButtonGroup component.
/// </summary>
public class MaviButtonGroupTests : ComponentTestBase
{
    [Fact]
    public void IconFontGlyphs_AreHiddenFromAssistiveTechnology()
    {
        var cut = Render<MaviButtonGroup>(parameters => parameters
            .Add(p => p.Buttons,
            [
                new ButtonModel { Title = "Back", StartIcon = "lni lni-chevron-left", EndIcon = "lni lni-check-square-2" }
            ]));

        cut.FindAll("button > i").Should().HaveCount(2)
            .And.OnlyContain(icon => icon.GetAttribute("aria-hidden") == "true");
    }

    [Theory]
    [InlineData(ButtonRole.Button, "button")]
    [InlineData(ButtonRole.Submit, "submit")]
    [InlineData(ButtonRole.Reset, "reset")]
    public void ButtonRole_SetsTheButtonsType(ButtonRole role, string type)
    {
        var cut = Render<MaviButtonGroup>(parameters => parameters
            .Add(p => p.Buttons, [new ButtonModel { Title = "Delete", ButtonRole = role }]));

        cut.Find("button").GetAttribute("type").Should().Be(type);
    }

    [Theory]
    [InlineData(ElementVariant.Filled)]
    [InlineData(ElementVariant.Outlined)]
    [InlineData(ElementVariant.Text)]
    public void OnlyButton_IsRoundedOnBothSides(ElementVariant variant)
    {
        var cut = Render<MaviButtonGroup>(parameters => parameters
            .Add(p => p.ElementVariant, variant)
            .Add(p => p.Buttons, [new ButtonModel { Title = "Only" }]));

        var classes = cut.Find("button").ClassList;

        classes.Should().Contain("rounded-md");
        classes.Should().NotContain(["rounded-l-none", "rounded-r-none", "-ml-px"]);
    }

    [Theory]
    [InlineData(ElementVariant.Filled)]
    [InlineData(ElementVariant.Outlined)]
    [InlineData(ElementVariant.Text)]
    public void ButtonDisabledByItsModel_HasNoHoverClass(ElementVariant variant)
    {
        var cut = Render<MaviButtonGroup>(parameters => parameters
            .Add(p => p.ElementVariant, variant)
            .Add(p => p.Buttons,
            [
                new ButtonModel { Title = "Left" },
                new ButtonModel { Title = "Middle", Disabled = true },
                new ButtonModel { Title = "Right" }
            ]));

        var hovering = cut.FindAll("button")
            .Select(button => button.ClassList.Any(name => name.StartsWith("hover:", StringComparison.Ordinal)));

        hovering.Should().Equal(true, false, true);
    }

    [Fact]
    public void AriaLabel_NamesItsButton()
    {
        var cut = Render<MaviButtonGroup>(parameters => parameters
            .Add(p => p.Buttons,
            [
                new ButtonModel { StartIcon = "lni lni-chevron-left", AriaLabel = "Previous" },
                new ButtonModel { Title = "Next" }
            ]));

        var buttons = cut.FindAll("button");

        buttons[0].GetAttribute("aria-label").Should().Be("Previous");
        buttons[1].HasAttribute("aria-label").Should().BeFalse();
    }
}
