using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     What a button's handlers may do with the dialog: open it again with a follow-up question, close it, or both. The
///     handlers are the <c>DialogButtonClick</c> parameter and the callback passed to <c>Display</c>.
/// </summary>
public sealed class MaviDialogFollowUpTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    private readonly BunitJSModuleInterop _module;
    private readonly IRenderedComponent<MaviDialog> _cut;
    private readonly List<string> _answers = [];

    private Func<DialogButtonClick, Task> _onDialogButtonClick = _ => Task.CompletedTask;

    public MaviDialogFollowUpTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(DIALOG_MODULE);
        _cut = Render<MaviDialog>(p => p.Add(x => x.DialogButtonClick, args => _onDialogButtonClick(args.ButtonClicked)));
    }

    private MaviDialog Dialog => _cut.Instance;

    private bool IsOpen => _module.Invocations["showModal"].Count > _module.Invocations["close"].Count;

    [Fact]
    public async Task DisplayFromTheCallback_KeepsTheDialogOpen_ForTheNewCallback()
    {
        await Display("First", async _ => await Dialog.Display("Second", Record("second")));

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();
        _cut.Find("h2").TextContent.Trim().Should().Be("Second");
        _answers.Should().BeEmpty("the second callback waits for the next click");

        await ClickAsync("Cancel");

        _answers.Should().Equal("second:Cancel");
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task DisplayWithoutACallbackFromTheCallback_KeepsTheDialogOpen()
    {
        await Display("First", async _ => await Dialog.Display("Done"));

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();
    }

    [Fact]
    public async Task CallbackThatAsksItselfAgain_RunsOnEveryClickUntilItStops()
    {
        async Task Ask(DialogButtonClick clicked)
        {
            _answers.Add($"{clicked}");

            if (_answers.Count < 2)
                await Dialog.Display("Again?", Ask);
        }

        await Display("Sure?", Ask);

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();

        await ClickAsync("Confirm");

        _answers.Should().HaveCount(2);
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task DisplayFromTheCloseButtonsCallback_KeepsTheDialogOpen()
    {
        await Display("Edit", async _ => await Dialog.Display("Discard the changes?", Record("discard")));

        await _cut.Find("button[title=Close]").ClickAsync(new());

        IsOpen.Should().BeTrue();

        await ClickAsync("Confirm");

        _answers.Should().Equal("discard:Confirm");
    }

    [Fact]
    public async Task DisplayFromDialogButtonClick_LeavesTheNewCallbackForTheNextClick()
    {
        await Display("First", Record("first"));
        _onDialogButtonClick = async _ =>
        {
            _onDialogButtonClick = _ => Task.CompletedTask;
            await Dialog.Display("Second", Record("second"));
        };

        await ClickAsync("Confirm");

        _answers.Should().Equal("first:Confirm");
        IsOpen.Should().BeTrue();

        await ClickAsync("Confirm");

        _answers.Should().Equal("first:Confirm", "second:Confirm");
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task HideFromDialogButtonClick_DropsTheCallback()
    {
        await Display("First", Record("first"));
        _onDialogButtonClick = async _ => await Dialog.Hide();

        await ClickAsync("Confirm");

        _answers.Should().BeEmpty();
        IsOpen.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HideFromTheCallback_ClosesTheDialog_AlsoAfterDisplay(bool displayFirst)
    {
        await Display("First", async _ =>
        {
            if (displayFirst)
                await Dialog.Display("Second", Record("second"));

            await Dialog.Hide();
        });

        await ClickAsync("Confirm");

        IsOpen.Should().BeFalse();

        await _cut.InvokeAsync(() => Dialog.Display("Unrelated"));
        await ClickAsync("Confirm");

        _answers.Should().BeEmpty("a closed dialog keeps no callback");
    }

    [Fact]
    public async Task HideThenDisplayFromTheCallback_LeavesTheNewDialogOpen()
    {
        await Display("First", async _ =>
        {
            await Dialog.Hide();
            await Dialog.Display("Second", Record("second"));
        });

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();

        await ClickAsync("Confirm");

        _answers.Should().Equal("second:Confirm");
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task CallbackThatThrows_LeavesTheDialogOpen_AndIsNotRunAgain()
    {
        await Display("First", _ =>
        {
            _answers.Add("thrown");
            throw new InvalidOperationException("save failed");
        });

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();

        await ClickAsync("Confirm");

        _answers.Should().Equal("thrown");
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task CloseOnUserActionOff_FollowUpReplacesTheCallback_AndCloseEndsIt()
    {
        await _cut.InvokeAsync(() => Dialog.Display(
            new MaviDialogBaseParameters { CloseOnUserAction = false },
            async _ => await Dialog.Display("Second", Record("second"))));

        await ClickAsync("Confirm");
        await ClickAsync("Confirm");
        await ClickAsync("Confirm");

        _answers.Should().Equal("second:Confirm");
        IsOpen.Should().BeTrue();

        await _cut.Find("button[title=Close]").ClickAsync(new());

        IsOpen.Should().BeFalse();
    }

    private Task Display(string title, Func<DialogButtonClick, Task> onButtonClick) =>
        _cut.InvokeAsync(() => Dialog.Display(title, onButtonClick));

    private Func<DialogButtonClick, Task> Record(string name) => clicked =>
    {
        _answers.Add($"{name}:{clicked}");
        return Task.CompletedTask;
    };

    private Task ClickAsync(string button) =>
        _cut.FindAll("button").Single(b => b.TextContent.Trim() == button).ClickAsync(new());
}
