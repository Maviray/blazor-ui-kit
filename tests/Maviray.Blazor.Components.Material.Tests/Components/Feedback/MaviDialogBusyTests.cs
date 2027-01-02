using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     A dialog is busy while a button is handled, and from <c>SetBusy</c> to <c>SetIdle</c>. Its buttons are then
///     disabled, and Escape is ignored.
/// </summary>
public sealed class MaviDialogBusyTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    // A handler that never gets its answer fails the test instead of hanging it.
    private static readonly TimeSpan PATIENCE = TimeSpan.FromSeconds(5);

    private readonly BunitJSModuleInterop _module;
    private readonly IRenderedComponent<MaviDialog> _cut;
    private readonly List<DialogButtonClick> _clicked = [];

    private Func<Task> _onDialogButtonClick = () => Task.CompletedTask;

    public MaviDialogBusyTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(DIALOG_MODULE);
        _cut = Render<MaviDialog>(p => p.Add(x => x.DialogButtonClick, args =>
        {
            _clicked.Add(args.ButtonClicked);
            return _onDialogButtonClick();
        }));
    }

    private MaviDialog Dialog => _cut.Instance;

    private bool IsOpen => _module.Invocations["showModal"].Count > _module.Invocations["close"].Count;

    [Fact]
    public async Task WhileAButtonIsHandled_AllButtonsAreDisabled_AndNoOtherClickCounts()
    {
        var work = new TaskCompletionSource();
        _onDialogButtonClick = () => work.Task;
        await _cut.InvokeAsync(() => Dialog.Display());
        EnabledButtons().Should().HaveCount(3);

        var confirm = ClickAsync("Confirm");

        await _cut.WaitForAssertionAsync(() => EnabledButtons().Should().BeEmpty());

        await ClickAsync("Confirm");
        await ClickAsync("Cancel");
        await _cut.Find("button[title=Close]").ClickAsync(new());
        await _cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        _clicked.Should().Equal(DialogButtonClick.Confirm);
        IsOpen.Should().BeTrue();

        work.SetResult();
        await confirm.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        IsOpen.Should().BeFalse();
        EnabledButtons().Should().HaveCount(3);
    }

    [Fact]
    public async Task SetBusy_LastsUntilSetIdle()
    {
        await _cut.InvokeAsync(() => Dialog.Display());
        await _cut.InvokeAsync(() => Dialog.SetBusy());

        EnabledButtons().Should().BeEmpty();

        await ClickAsync("Confirm");

        _clicked.Should().BeEmpty();
        IsOpen.Should().BeTrue();
        IsSpinning().Should().BeTrue();

        await _cut.InvokeAsync(() => Dialog.SetIdle());

        EnabledButtons().Should().HaveCount(3);
        IsSpinning().Should().BeFalse();
    }

    [Theory]
    [InlineData("returns")]
    [InlineData("throws")]
    [InlineData("hides and displays")]
    public async Task SetBusyByAHandler_EndsWithTheHandler(string handler)
    {
        _onDialogButtonClick = async () =>
        {
            await Dialog.SetBusy();

            if (handler == "throws")
                throw new InvalidOperationException("save failed");

            if (handler == "hides and displays")
            {
                await Dialog.Hide();
                await Dialog.Display("Next");
            }
        };
        await _cut.InvokeAsync(() => Dialog.Display(new MaviDialogBaseParameters { CloseOnUserAction = false }));

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();
        IsSpinning().Should().BeFalse();
        EnabledButtons().Should().HaveCount(3);
    }

    [Fact]
    public async Task SetBusyOutsideAHandler_LastsAcrossHideAndDisplay()
    {
        await _cut.InvokeAsync(() => Dialog.Display());
        await _cut.InvokeAsync(() => Dialog.SetBusy());

        await _cut.InvokeAsync(() => Dialog.Hide());
        await _cut.InvokeAsync(() => Dialog.Display());

        IsSpinning().Should().BeTrue();
        EnabledButtons().Should().BeEmpty();

        await _cut.InvokeAsync(() => Dialog.SetIdle());

        EnabledButtons().Should().HaveCount(3);
    }

    // The follow-up's answer may be the button that was pressed for the first question.
    [Theory]
    [InlineData("Confirm")]
    [InlineData("Cancel")]
    public async Task HandlerThatAwaitsTheFollowUpsCallback_GetsTheAnswer(string answer)
    {
        var answered = new TaskCompletionSource<DialogButtonClick>();
        DialogButtonClick? received = null;
        await _cut.InvokeAsync(() => Dialog.Display("First", async _ =>
        {
            await Dialog.Display("Second", clicked =>
            {
                answered.SetResult(clicked);
                return Task.CompletedTask;
            });
            received = await answered.Task;
        }));

        var first = ClickAsync("Confirm");

        await _cut.WaitForAssertionAsync(() => EnabledButtons().Should().HaveCount(3));
        IsSpinning().Should().BeFalse();
        _cut.Find("h2").TextContent.Trim().Should().Be("Second");

        await ClickAsync(answer);
        await first.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        await _cut.WaitForAssertionAsync(() => received.Should().Be(Enum.Parse<DialogButtonClick>(answer)));
        IsOpen.Should().BeFalse();
        IsSpinning().Should().BeFalse();
    }

    [Fact]
    public async Task HandlerThatAwaitsTheNextDialogButtonClick_GetsTheAnswer()
    {
        var answered = new TaskCompletionSource();
        var done = false;
        var callbacks = new List<DialogButtonClick>();
        _onDialogButtonClick = async () =>
        {
            _onDialogButtonClick = () =>
            {
                answered.SetResult();
                return Task.CompletedTask;
            };
            await Dialog.Display();
            await answered.Task;
            done = true;
        };
        await _cut.InvokeAsync(() => Dialog.Display("Sure?", clicked =>
        {
            callbacks.Add(clicked);
            return Task.CompletedTask;
        }));

        var first = ClickAsync("Confirm");

        await _cut.WaitForAssertionAsync(() => EnabledButtons().Should().HaveCount(3));

        await ClickAsync("Confirm");
        await first.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        await _cut.WaitForAssertionAsync(() => done.Should().BeTrue());
        _clicked.Should().Equal(DialogButtonClick.Confirm, DialogButtonClick.Confirm);
        callbacks.Should().Equal([DialogButtonClick.Confirm], "it was registered for the first click, and runs once");
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task SetBusyByAHandlerAfterTheFollowUpWasAnswered_EndsWithTheHandler()
    {
        var answered = new TaskCompletionSource();
        var work = new TaskCompletionSource();
        await _cut.InvokeAsync(() => Dialog.Display("First", async _ =>
        {
            await Dialog.Display("Second", _ =>
            {
                answered.SetResult();
                return Task.CompletedTask;
            });
            await answered.Task;
            await Task.Yield();
            await Dialog.SetBusy();
            await work.Task;
        }));
        var first = ClickAsync("Confirm");
        await ClickAsync("Cancel");

        await _cut.WaitForAssertionAsync(() => IsSpinning().Should().BeTrue());

        work.SetResult();
        await first.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        await _cut.WaitForAssertionAsync(() => IsSpinning().Should().BeFalse());
        await _cut.InvokeAsync(() => Dialog.Display("Unrelated"));
        EnabledButtons().Should().HaveCount(3);
    }

    // A handler may show the spinner for a check, and only then find that it has to ask.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FollowUpAskedAfterSetBusy_CanBeAnswered(bool afterAnEarlierAnswer)
    {
        // Continued after the click that answered is done with, not inside it.
        var earlier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var answered = new TaskCompletionSource();
        await _cut.InvokeAsync(() => Dialog.Display("First", async _ =>
        {
            if (afterAnEarlierAnswer)
            {
                await Dialog.Display("Second", _ =>
                {
                    earlier.SetResult();
                    return Task.CompletedTask;
                });
                await earlier.Task;
            }

            await Dialog.SetBusy();
            await Dialog.Display("Overwrite?", _ =>
            {
                answered.SetResult();
                return Task.CompletedTask;
            });
            await answered.Task;
        }));

        var first = ClickAsync("Confirm");

        if (afterAnEarlierAnswer)
            await ClickAsync("Confirm");

        await _cut.WaitForAssertionAsync(() => _cut.Find("h2").TextContent.Trim().Should().Be("Overwrite?"));
        await _cut.WaitForAssertionAsync(() => EnabledButtons().Should().HaveCount(3));
        IsSpinning().Should().BeFalse();

        await ClickAsync("Confirm");
        await first.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        await _cut.WaitForAssertionAsync(() => answered.Task.IsCompleted.Should().BeTrue());
    }

    [Fact]
    public async Task DialogButtonClickThatThrows_KeepsTheCallbackForTheNextClick()
    {
        var callbacks = 0;
        _onDialogButtonClick = () =>
        {
            _onDialogButtonClick = () => Task.CompletedTask;
            throw new InvalidOperationException("save failed");
        };
        await _cut.InvokeAsync(() => Dialog.Display("First", _ =>
        {
            callbacks++;
            return Task.CompletedTask;
        }));

        await ClickAsync("Confirm");
        await ClickAsync("Confirm");

        callbacks.Should().Be(1);
        IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task SetIdleWhileAButtonIsHandled_LeavesTheDialogBusyUntilTheHandlerIsDone()
    {
        var work = new TaskCompletionSource();
        _onDialogButtonClick = async () =>
        {
            await Dialog.SetBusy();
            await Dialog.SetIdle();
            await work.Task;
        };
        await _cut.InvokeAsync(() => Dialog.Display());

        var confirm = ClickAsync("Confirm");

        await _cut.WaitForAssertionAsync(() => IsSpinning().Should().BeTrue());
        EnabledButtons().Should().BeEmpty();

        work.SetResult();
        await confirm.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        IsSpinning().Should().BeFalse();
    }

    [Fact]
    public async Task HandlerThatThrows_EnablesTheButtonsAgain()
    {
        _onDialogButtonClick = () => throw new InvalidOperationException("save failed");
        await _cut.InvokeAsync(() => Dialog.Display());

        await ClickAsync("Confirm");

        IsOpen.Should().BeTrue();
        EnabledButtons().Should().HaveCount(3);
    }

    // A handler may close the dialog and go on working. The dialog opened after that is another one.
    [Fact]
    public async Task DisplayAfterAHandlerHidTheDialog_IsNotBusy_AndTheHandlerLeavesItOpen()
    {
        var work = new TaskCompletionSource();
        _onDialogButtonClick = async () =>
        {
            _onDialogButtonClick = () => Task.CompletedTask;
            await Dialog.Hide();
            await work.Task;
        };
        await _cut.InvokeAsync(() => Dialog.Display());
        var confirm = ClickAsync("Confirm");

        await _cut.InvokeAsync(() => Dialog.Display("Next"));

        EnabledButtons().Should().HaveCount(3);
        IsSpinning().Should().BeFalse();

        work.SetResult();
        await confirm.WaitAsync(PATIENCE, Xunit.TestContext.Current.CancellationToken);

        IsOpen.Should().BeTrue();
    }

    private IEnumerable<AngleSharp.Dom.IElement> EnabledButtons() =>
        _cut.FindAll("dialog button").Where(b => !b.HasAttribute("disabled"));

    // The spinner stays in the markup; the backdrop around it is hidden while the dialog is idle.
    private bool IsSpinning() =>
        !_cut.Find("[role=progressbar]").Closest("[role=presentation]")!.ClassList.Contains("hidden");

    private Task ClickAsync(string button) =>
        _cut.FindAll("button").Single(b => b.TextContent.Trim() == button).ClickAsync(new());
}
