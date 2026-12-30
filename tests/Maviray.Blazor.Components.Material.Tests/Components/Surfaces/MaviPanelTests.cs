using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Tests.Components.Surfaces;

public class MaviPanelTests : ComponentTestBase
{
    [Fact]
    public void LaterChangeOfColor_IsRendered()
    {
        var cut = Render<MaviPanel>(p => p.Add(x => x.ThemeColorScheme, ThemeColorScheme.Primary));

        cut.Render(p => p.Add(x => x.ThemeColorScheme, ThemeColorScheme.Alert));

        var alert = ThemeRoleClasses.For(ThemeColorScheme.Alert);
        var panel = cut.Find("div");
        panel.ClassList.Should().Contain(alert.TonalBorder);
        panel.FirstElementChild!.ClassList.Should().Contain(alert.Text);
    }
}
