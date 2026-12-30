// Opens a native dialog as a modal dialog. The browser then keeps focus inside it, makes the rest of the page inert,
// sends Escape as a cancel event and, when the dialog closes, returns focus to the element that opened it. A dialog
// that is modal already stays as it is; one opened without being modal makes showModal throw, and .NET falls back.
export function showModal(dialog) {
    if (!dialog || dialog.matches(':modal')) return;

    keepOpenOnCancel(dialog);
    commitFieldOnEscape(dialog);
    closeOnBackdropClick(dialog);
    restoreFocusToButton(dialog);
    keepFocusWhileBusy(dialog);
    rememberFocus(dialog);

    // Still known when the browser closed the dialog by itself and .NET keeps it open. showModal focuses the dialog's
    // first control, as for a new opening, so what had the focus gets it back.
    const { _maviFocused: focused, _maviHeld: held } = dialog;

    dialog.showModal();
    giveFocusBack(dialog, focused, held);
}

// Closes the dialog. The browser fires its close event, and returns focus to the element that opened it.
export function close(dialog) {
    if (!dialog) return;

    forgetFocus(dialog);

    if (dialog.open) {
        dialog.close();
    }
}

// Whether the dialog is open now. A close event can arrive after the dialog was opened again: this tells .NET which.
export function isOpen(dialog) {
    return !!dialog && dialog.open;
}

// Escape sends the open dialog a cancel event, whose default closes it. Cancelling the default leaves the decision to
// .NET, which closes the dialog as its close button does, or keeps it open while it is busy. Razor can't write
// @oncancel:preventDefault, so the script does it. A widget inside the dialog that handles Escape itself cancels the
// keydown, and then no cancel event comes at all.
function keepOpenOnCancel(dialog) {
    if (dialog._maviKeepsOpenOnCancel) return;

    dialog.addEventListener('cancel', (event) => event.preventDefault());
    dialog._maviKeepsOpenOnCancel = true;
}

// A field bound on change, such as a text or date field that isn't Immediate, sends what was typed only when it loses
// focus. Escape doesn't move the focus, so the cancel event that follows the keydown would reach .NET before the typed
// value, and a drawer's CanClose would see the value from before the typing. Blurring the field sends its change
// first, as a press on the × does, and focusing it again leaves the person where they were if the dialog stays open.
// An Escape a widget inside has handled, such as an open list's, is cancelled and brings no cancel event, so the field
// keeps its focus. A field in a dialog shown inside this one's content belongs to that dialog, whose listener commits it.
function commitFieldOnEscape(dialog) {
    if (dialog._maviCommitsFieldOnEscape) return;

    dialog.addEventListener('keydown', (event) => {
        if (event.key !== 'Escape' || event.defaultPrevented) return;

        const field = document.activeElement;
        if ((field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement) && field.closest('dialog') === dialog) {
            field.blur();
            field.focus({ preventScroll: true });
        }
    });
    dialog._maviCommitsFieldOnEscape = true;
}

// Remembers what has the focus in the dialog, for the dialog to open again with it. The browser can close a dialog by
// itself, as Chrome does on a second Escape after a cancelled one, and gives the focus to the element that opened it
// before the close event. .NET opens the dialog again when it is busy, or when the drawer's CanClose refuses.
function rememberFocus(dialog) {
    if (dialog._maviRemembersFocus) return;

    dialog.addEventListener('focusin', (event) => {
        if (event.target.closest('dialog') === dialog) dialog._maviFocused = event.target;
    });
    dialog._maviRemembersFocus = true;
}

// The dialog was closed by .NET, so its next opening starts afresh.
function forgetFocus(dialog) {
    dialog._maviFocused = null;
    dialog._maviHeld = null;
}

// Focuses what had the focus when the browser closed the dialog. While the dialog is busy that is the dialog itself,
// which goes on holding the focus for an element of the content; the busy state may also have ended meanwhile. An
// element that can't take the focus now, such as a disabled button, leaves it where showModal put it.
function giveFocusBack(dialog, focused, held) {
    if (held?.isConnected && !held.closest('[inert]')) {
        held.focus({ preventScroll: true });
    } else if (focused?.isConnected) {
        focused.focus({ preventScroll: true });
        dialog._maviHeld = held;
    }
}

// MaviDialog disables its buttons while it is busy, and a disabled button loses focus to the page's body. When the
// button is enabled again and focus is still nowhere, it goes back, so a keyboard user carries on where they were in a
// dialog that stays open. Only the buttons marked data-mavi-actions, and only those of this dialog.
function restoreFocusToButton(dialog) {
    if (dialog._maviRestoresFocus) return;

    let focused = null;
    let disabledWhileFocused = null;

    dialog.addEventListener('focusin', (event) => {
        focused = event.target;
    });
    new MutationObserver(() => {
        if (focused?.disabled && focused.closest('[data-mavi-actions]') && focused.closest('dialog') === dialog) {
            disabledWhileFocused = focused;
        } else if (disabledWhileFocused && !disabledWhileFocused.disabled) {
            const active = document.activeElement;
            if (!active || active === document.body || active === dialog) {
                disabledWhileFocused.focus();
            }
            disabledWhileFocused = null;
        }
    }).observe(dialog, { attributes: true, attributeFilter: ['disabled'], subtree: true });
    dialog._maviRestoresFocus = true;
}

// The content, marked data-mavi-content, is inert while the dialog is busy, and the browser takes the focus from an
// inert element. The dialog holds it meanwhile, and the element gets it back when the busy state ends, unless the user
// has focused something else or the dialog is closing. It watches the attributes, not a call from .NET: in Blazor
// Server the render arrives first. Only this dialog's own content: a dialog shown inside it has its own listeners.
function keepFocusWhileBusy(dialog) {
    if (dialog._maviKeepsFocusWhileBusy) return;

    // Focus in a dialog shown inside this one's content doesn't count: closing that dialog brings the focus back here.
    dialog.addEventListener('focusin', (event) => {
        if (event.target !== dialog && event.target.closest('dialog') === dialog) dialog._maviHeld = null;
    });

    const giveBack = () => {
        const held = dialog._maviHeld;
        const active = document.activeElement;
        const nowhere = !active || active === document.body || active === dialog;

        if (nowhere && held?.isConnected) {
            held.focus({ preventScroll: true });
        }
        dialog._maviHeld = null;
    };

    new MutationObserver((records) => {
        for (const { target: content } of records) {
            if (!content.hasAttribute('data-mavi-content') || content.closest('dialog') !== dialog) continue;

            const active = document.activeElement;

            if (content.dataset.maviContent !== 'open') {
                // .NET is closing the dialog, or leaves it closed after the browser closed it.
                forgetFocus(dialog);
            } else if (content.inert) {
                // Still the active element here: the browser moves the focus away only later. A field of a dialog
                // shown inside the content stays usable, and keeps the focus.
                if (content.contains(active) && active.closest('dialog') === dialog) {
                    dialog._maviHeld = active;
                    dialog.focus({ preventScroll: true });
                }
            } else if (dialog._maviHeld && dialog.open) {
                // A dialog shown inside the content may still be open, about to close: the focus comes back after it.
                const above = active?.closest('dialog');
                if (above && above !== dialog && dialog.contains(above)) {
                    above.addEventListener('close', giveBack, { once: true });
                } else {
                    giveBack();
                }
            }
        }
    }).observe(dialog, { attributes: true, attributeFilter: ['inert', 'data-mavi-content'], subtree: true });
    dialog._maviKeepsFocusWhileBusy = true;
}

// A click on the backdrop sends the dialog the cancel event that Escape sends, so .NET closes it the same way (and
// ignores it while the dialog is busy). The dialog fills the viewport, so the backdrop is what the wrapper div shows
// around the content: the dialog itself or its own element marked data-mavi-backdrop. A dialog shown inside this one's
// content is its descendant, so that dialog's events bubble here too, and its wrapper is not this dialog's backdrop.
// A click counts only when the press and the release both land on it. When they land on different elements, such as a
// text selection dragged out of the content, the browser targets the click at their common ancestor, which is the
// wrapper, so the click target alone can't tell a backdrop click from a drag. The flag is read at click time from
// data-close-on-backdrop, which .NET renders.
function closeOnBackdropClick(dialog) {
    if (dialog._maviClosesOnBackdrop) return;

    const isBackdrop = (target) => target === dialog
        || (target instanceof Element && target.hasAttribute('data-mavi-backdrop') && target.closest('dialog') === dialog);
    let pressedOnBackdrop = false;
    let releasedOnBackdrop = false;

    dialog.addEventListener('pointerdown', (event) => {
        pressedOnBackdrop = isBackdrop(event.target);
        releasedOnBackdrop = false;
    });
    dialog.addEventListener('pointerup', (event) => {
        releasedOnBackdrop = isBackdrop(event.target);
    });
    dialog.addEventListener('click', (event) => {
        if (dialog.dataset.closeOnBackdrop === 'true' && pressedOnBackdrop && releasedOnBackdrop && isBackdrop(event.target)) {
            dialog.dispatchEvent(new Event('cancel', { cancelable: true }));
        }

        pressedOnBackdrop = false;
        releasedOnBackdrop = false;
    });
    dialog._maviClosesOnBackdrop = true;
}
