using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class MaviBackdropTests : ComponentTestBase
{
    [Fact]
    public async Task InitiallyActive_HiddenBackdrop_StaysHiddenWhenParametersAreSetAgain()
    {
        var cut = Render<MaviBackdrop>(p => p.Add(x => x.InitiallyActive, true));
        cut.Instance.Active.Should().BeTrue("it starts shown");

        await cut.InvokeAsync(() => cut.Instance.Hide());
        cut.Render(p => p.Add(x => x.InitiallyActive, true));

        cut.Instance.Active.Should().BeFalse();
        cut.Find("div").ClassList.Should().Contain("hidden");
    }
}
