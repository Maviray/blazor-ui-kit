using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviValidationMessageTests : ComponentTestBase
{
    [Fact]
    public async Task Show_UsesTheAlertTextToken()
    {
        var cut = Render<MaviValidationMessage>();

        await cut.InvokeAsync(() => cut.Instance.Show("Required"));

        var message = cut.Find("div");
        message.TextContent.Trim().Should().Be("Required");
        message.ClassList.Should().Contain("text-(--theme-alert-text)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
    }

    [Fact]
    public async Task ClassAndStyle_GoOnTheMessage()
    {
        var cut = Render<MaviValidationMessage>(p => p.Add(x => x.Class, "marker-class").Add(x => x.Style, "outline-width: 7px"));

        await cut.InvokeAsync(() => cut.Instance.Show("Required"));

        var message = cut.Find("div");
        message.ClassList.Should().Contain(["marker-class", "text-(--theme-alert-text)"]);
        message.GetAttribute("style").Should().Be("outline-width: 7px");
    }
}
