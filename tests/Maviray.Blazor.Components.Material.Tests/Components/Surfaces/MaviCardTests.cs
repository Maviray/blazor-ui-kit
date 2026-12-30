using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Tests.Components.Surfaces;

public class MaviCardTests : ComponentTestBase
{
    [Fact]
    public void LaterChangesOfColorVariantAndWidth_AreRendered()
    {
        var cut = Render<MaviCard>(p => p
            .Add(x => x.Width, "w-64")
            .Add(x => x.ElementVariant, ElementVariant.Filled)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Primary));

        cut.Render(p => p
            .Add(x => x.Width, "w-full")
            .Add(x => x.ElementVariant, ElementVariant.Outlined)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Alert));

        var alert = ThemeRoleClasses.For(ThemeColorScheme.Alert);
        var card = cut.Find("div");
        card.ClassList.Should().Contain(["w-full", "border", alert.TonalBorder, alert.Text]);
        card.ClassList.Should().NotContain("w-64");
        card.FirstElementChild!.ClassList.Should().Contain("border-b");
    }
}
