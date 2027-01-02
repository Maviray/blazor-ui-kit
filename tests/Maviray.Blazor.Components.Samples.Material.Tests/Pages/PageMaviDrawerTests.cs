using Maviray.Blazor.Components.Samples.Material.Client.Pages.Surfaces;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

public class PageMaviDrawerTests : SampleTestBase
{
    private const string QUESTION = "Discard your changes?";

    [Fact]
    public void Cancel_AfterATopicIsPicked_Asks()
    {
        var cut = OpenSettings();
        ToggleTopic(cut, 0);

        ClickFooterButton(cut, "Cancel");

        SettingsText(cut).Should().Contain(QUESTION);
    }

    [Fact]
    public void Cancel_AfterATopicIsPickedAndRemoved_DoesNotAsk()
    {
        var cut = OpenSettings();
        ToggleTopic(cut, 0);
        ToggleTopic(cut, 0);

        ClickFooterButton(cut, "Cancel");

        SettingsText(cut).Should().NotContain(QUESTION);
    }

    [Fact]
    public void Cancel_AfterASavedTopicIsRemovedAndPickedAgain_DoesNotAsk()
    {
        var cut = OpenSettings();
        ToggleTopic(cut, 0);
        ToggleTopic(cut, 1);
        ClickFooterButton(cut, "Save");
        cut.Find("#open-settings").Click();

        // The topic comes back behind the other one.
        ToggleTopic(cut, 0);
        ToggleTopic(cut, 0);
        ClickFooterButton(cut, "Cancel");

        SettingsText(cut).Should().NotContain(QUESTION);
    }

    private IRenderedComponent<PageMaviDrawer> OpenSettings()
    {
        var cut = Render<PageMaviDrawer>();
        cut.Find("#open-settings").Click();

        return cut;
    }

    private static void ToggleTopic(IRenderedComponent<PageMaviDrawer> cut, int index)
    {
        if (cut.Find("#drawer-topics").GetAttribute("aria-expanded") == "false")
        {
            cut.Find("#drawer-topics").Click();
        }

        cut.FindAll("#settings-drawer [role='option']")[index].Click();
    }

    // The footer comes after the dialogs in the drawer's body, which have buttons of their own.
    private static void ClickFooterButton(IRenderedComponent<PageMaviDrawer> cut, string title) =>
        cut.FindAll($"#settings-drawer button[title='{title}']").Last().Click();

    // Only the drawer: the page's code example holds the question too.
    private static string SettingsText(IRenderedComponent<PageMaviDrawer> cut) => cut.Find("#settings-drawer").TextContent;
}
