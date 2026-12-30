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
}
