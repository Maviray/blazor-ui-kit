using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Core.Extensions;
using Microsoft.AspNetCore.Components;

namespace Maviray.Blazor.Components.Material.Components.Feedback;

public abstract class MaviDialogBase : MaviComponentBase
{
    /// <summary>
    ///     Optional per-invocation callback supplied by the caller of
    ///     <see cref="Display(Func{Core.Enums.DialogButtonClick, Task})" />.
    ///     Only the delegate passed to the most recent <c>Display</c> call is retained, and its lifetime ends as soon as the
    ///     user reacts by clicking a button or the dialog is otherwise closed.
    /// </summary>
    private Func<DialogButtonClick, Task>? _onButtonClick;

    // How many callbacks were passed to Display, and how often the dialog was hidden, to tell what a handler did.
    private int _callbacksRegistered;
    private int _hides;

    // The latest click being handled. Hide takes it away: the click then has nothing left to close, and a dialog
    // displayed after that is not busy with it. So does a later click, on what was displayed during this one.
    private object? _handledClick;

    // Display was called since that click, so the dialog has something new to show: it takes clicks again, and stays
    // open after this one.
    private bool _displayedDuringClick;

    // How many clicks are being handled now, those that Hide or a later click took over included.
    private int _clicksRunning;

    // Completed when the dialog is displayed while the press of one of its buttons is handled.
    private TaskCompletionSource? _askedAgain;

    private bool IsBusyNow => _busyByApp || (_handledClick is not null && !_displayedDuringClick);

    protected bool Visible;

    // Whether the dialog is busy, as IsBusyNow says.
    protected bool Busy;

    // SetBusy was called and SetIdle not yet. Called while a button is handled, it ends with that handling at the latest.
    private bool _busyByApp;

    [Parameter]
    public MaviDialogBaseParameters MaviDialogBaseParameters { get; set; } = new();

    [Parameter]
    public EventCallback<DialogButtonClickEventArgs> DialogButtonClick { get; set; }

    /// <summary>
    ///     Runs <see cref="DialogButtonClick" /> and then the callback passed to <c>Display</c>, and closes the dialog, as
    ///     <see cref="MaviDialogBaseParameters.CloseOnUserAction" /> says for Confirm and Cancel. The dialog stays open when
    ///     either of them calls <c>Display</c>, or throws. <see cref="Hide" /> from either closes it and drops the callback.
    ///     The dialog is busy until both are done, or until one of them calls <c>Display</c>, which asks something new. A
    ///     <see cref="SetBusy" /> from either ends with them. Does nothing when the dialog is busy already.
    /// </summary>
    protected async Task HandleButtonClick(MouseClickEventArgs mouseEventArgs, DialogButtonClick buttonClicked)
    {
        // A click that arrives before the buttons are shown as disabled, or while the app has the dialog busy.
        if (Busy)
            return;

        var click = new object();

        try
        {
            Busy = true;
            _clicksRunning++;
            _handledClick = click;
            _displayedDuringClick = false;

            if (EnableLifeCycleLogging)
            {
                Logger?.LogDebugLifeCycle(GetType(), Id, $"DialogButtonClick: {buttonClicked}");
            }

            // This click answers the callback registered before it, and takes it: one registered from here on is for the
            // next click, which may come while this one is still handled.
            var onButtonClick = _onButtonClick;
            _onButtonClick = null;
            var callbacksRegistered = _callbacksRegistered;
            var hides = _hides;

            try
            {
                if (DialogButtonClick.HasDelegate)
                {
                    await DialogButtonClick.InvokeAsync(new(Id, buttonClicked, mouseEventArgs));
                }
            }
            catch
            {
                // Not answered: the callback waits for the next click, unless the handler replaced or dropped it first.
                if (Visible && hides == _hides && callbacksRegistered == _callbacksRegistered)
                {
                    _onButtonClick = onButtonClick;
                }

                throw;
            }

            // Hide drops the callback, also one that was still waiting for this click.
            if (onButtonClick is not null && hides == _hides)
            {
                await onButtonClick(buttonClicked);
            }

            if (_handledClick == click && !_displayedDuringClick &&
                (buttonClicked == Core.Enums.DialogButtonClick.Close || MaviDialogBaseParameters.CloseOnUserAction))
            {
                Visible = false;
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, "failure while processing user button click event.");
        }
        finally
        {
            var wasBusy = Busy;
            _clicksRunning--;

            if (_handledClick == click)
            {
                _handledClick = null;
            }

            // No click starts while the app has the dialog busy, so a SetBusy still on here came from a handler.
            _busyByApp = false;
            Busy = IsBusyNow;

            // A button that was let go for a follow-up question renders nothing when its handling ends.
            if (wasBusy != Busy)
            {
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    // For the dialog's own buttons. A button takes no click while its OnClick runs, and the answer to a follow-up
    // question may be the button that was pressed, so for the button the press ends once the dialog is displayed again.
    private protected async Task PressButton(MouseClickEventArgs mouseEventArgs, DialogButtonClick buttonClicked)
    {
        if (Busy)
            return;

        var askedAgain = new TaskCompletionSource();
        _askedAgain = askedAgain;

        await await Task.WhenAny(HandleButtonClick(mouseEventArgs, buttonClicked), askedAgain.Task);
    }

    /// <summary>
    ///     Escape on the open dialog, which the browser sends as the dialog's cancel event, acts like the close button.
    ///     While the dialog is busy, Escape is ignored and the dialog stays open.
    /// </summary>
    protected async Task HandleCancel()
    {
        if (Busy || !Visible)
            return;

        await HandleButtonClick(new MouseClickEventArgs(null) { Type = "cancel" }, Core.Enums.DialogButtonClick.Close);
    }

    public async Task Display(MaviDialogBaseParameters parameters)
    {
        MaviDialogBaseParameters.Update(parameters);
        await Display();
    }

    /// <summary>
    ///     Displays the dialog with the given title, which is its heading and names it.
    /// </summary>
    public async Task Display(string title)
    {
        MaviDialogBaseParameters.Title = title;
        await Display();
    }

    /// <summary>
    ///     Displays the dialog and registers a callback invoked when the user reacts to it.
    ///     Replaces any callback registered by a previous <c>Display</c> call (latest wins).
    /// </summary>
    public async Task Display(MaviDialogBaseParameters parameters, Func<DialogButtonClick, Task> onButtonClick)
    {
        Register(onButtonClick);
        MaviDialogBaseParameters.Update(parameters);
        await Display();
    }

    /// <summary>
    ///     Displays the dialog with the given title, which is its heading and names it, and registers a callback invoked
    ///     when the user reacts to it. Replaces any callback registered by a previous <c>Display</c> call (latest wins).
    /// </summary>
    public async Task Display(string title, Func<DialogButtonClick, Task> onButtonClick)
    {
        Register(onButtonClick);
        MaviDialogBaseParameters.Title = title;
        await Display();
    }

    /// <summary>
    ///     Displays the dialog and registers a callback invoked when the user reacts to it.
    ///     Replaces any callback registered by a previous <c>Display</c> call (latest wins).
    /// </summary>
    public async Task Display(Func<DialogButtonClick, Task> onButtonClick)
    {
        Register(onButtonClick);
        await Display();
    }

    /// <summary>
    ///     Displays the dialog; every <c>Display</c> overload ends here. Called while a button is handled, such as for a
    ///     follow-up question, it keeps the dialog open after that button, and the dialog takes clicks again at once: it
    ///     ends the busy state, also one that a handler started with <see cref="SetBusy" />.
    /// </summary>
    public Task Display()
    {
        _displayedDuringClick = true;
        var handling = _clicksRunning > 0;

        if (handling)
        {
            // The user has to be able to answer, also when a handler called SetBusy before it asked.
            _busyByApp = false;
            Busy = IsBusyNow;
        }

        _askedAgain?.TrySetResult();

        if (Visible)
        {
            return handling ? InvokeAsync(StateHasChanged) : Task.CompletedTask;
        }

        Visible = true;

        StateHasChanged();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        return Task.CompletedTask;
    }

    public Task Hide()
    {
        if (!Visible)
        {
            return Task.CompletedTask;
        }

        // The dialog is closing without a button reaction; end the pending callback's lifetime.
        _onButtonClick = null;
        _hides++;

        // What a handler set busy ends here too; what the app set outside one stays.
        if (_handledClick is not null)
        {
            _handledClick = null;
            _busyByApp = false;
            Busy = false;
        }

        Visible = false;

        StateHasChanged();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        return Task.CompletedTask;
    }

    private void Register(Func<DialogButtonClick, Task> onButtonClick)
    {
        _onButtonClick = onButtonClick;
        _callbacksRegistered++;
    }

    /// <summary>
    ///     Shows the spinner, disables the buttons and ignores Escape and backdrop clicks, until <see cref="SetIdle" />.
    ///     Called while a button is handled, it ends with that handling at the latest, also when the handler throws or
    ///     hides the dialog.
    /// </summary>
    public async Task SetBusy()
    {
        _busyByApp = true;

        if (!Busy)
        {
            Busy = true;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    ///     Ends the busy state that <see cref="SetBusy" /> started. A dialog that is handling a button stays busy until
    ///     that is done, or until the handler calls <c>Display</c>.
    /// </summary>
    public async Task SetIdle()
    {
        _busyByApp = false;

        if (Busy != IsBusyNow)
        {
            Busy = IsBusyNow;
            await InvokeAsync(StateHasChanged);
        }
    }
}