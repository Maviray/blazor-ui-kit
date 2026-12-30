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

    // Counts the callbacks passed to Display, to tell one registered while a click is handled from the click's own, also
    // when both are the same delegate.
    private int _callbacksRegistered;

    // The click being handled. Hide takes it away: the click then has nothing left to answer or to close.
    private object? _handledClick;

    // Display was called since that click, so the dialog has something new to show and stays open.
    private bool _displayedDuringClick;

    protected bool Visible;

    protected bool Busy;

    [Parameter]
    public MaviDialogBaseParameters MaviDialogBaseParameters { get; set; } = new();

    [Parameter]
    public EventCallback<DialogButtonClickEventArgs> DialogButtonClick { get; set; }

    /// <summary>
    ///     Runs <see cref="DialogButtonClick" /> and then the callback passed to <c>Display</c>, and closes the dialog, as
    ///     <see cref="MaviDialogBaseParameters.CloseOnUserAction" /> says for Confirm and Cancel. The dialog stays open when
    ///     either of them calls <c>Display</c>, or throws. <see cref="Hide" /> from either closes it and drops the callback.
    /// </summary>
    protected async Task HandleButtonClick(MouseClickEventArgs mouseEventArgs, DialogButtonClick buttonClicked)
    {
        var click = new object();

        try
        {
            Busy = true;
            _handledClick = click;
            _displayedDuringClick = false;

            if (EnableLifeCycleLogging)
            {
                Logger?.LogDebugLifeCycle(GetType(), Id, $"DialogButtonClick: {buttonClicked}");
            }

            // This click answers the callback registered before it. One registered from here on is for the next click.
            var onButtonClick = _onButtonClick;
            var callbacksRegistered = _callbacksRegistered;

            if (DialogButtonClick.HasDelegate)
            {
                await DialogButtonClick.InvokeAsync(new(Id, buttonClicked, mouseEventArgs));
            }

            if (_handledClick == click && onButtonClick is not null)
            {
                // Its lifetime ends with this user reaction. Clearing before invoking lets the callback register another.
                if (callbacksRegistered == _callbacksRegistered)
                {
                    _onButtonClick = null;
                }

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
            if (_handledClick == click)
            {
                _handledClick = null;
            }

            Busy = false;
        }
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
    ///     follow-up question, it keeps the dialog open after that button.
    /// </summary>
    public Task Display()
    {
        _displayedDuringClick = true;

        if (Visible)
        {
            return Task.CompletedTask;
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
        _handledClick = null;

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

    public async Task SetBusy()
    {
        if (!Busy)
        {
            Busy = true;
            await InvokeAsync(StateHasChanged);
        }
    }

    public async Task SetIdle()
    {
        if (Busy)
        {
            Busy = false;
            await InvokeAsync(StateHasChanged);
        }
    }
}