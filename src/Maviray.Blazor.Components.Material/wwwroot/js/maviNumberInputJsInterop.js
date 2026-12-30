// A number input reports "" for text it cannot read, such as "1-2" or "1e". This tells the component when that is so.
// The browser fires no change event when the value was "" before as well, so one is raised on Enter and when the field
// is left.
export function watchBadInput(input, state) {
    if (!input || !state) return;

    // Whether the text is unreadable now, and whether it was at the last change event.
    let bad = false;
    let committed = false;
    // Whether the change event of this Enter press was raised here.
    let raisedOnEnter = false;

    // Read while typing only: by the change event Chrome may have dropped a lone "-", and then calls the input valid.
    // These listeners run before Blazor's, which are on the document, so .NET knows before it gets the event.
    input.addEventListener('input', () => {
        raisedOnEnter = false;
        const now = input.validity.badInput;

        if (now || bad) {
            bad = now;
            state.invokeMethodAsync('Set', now);
        }
    });

    input.addEventListener('change', (e) => {
        // After a number, the unreadable text reads as a changed value, and the browser sends its own event for the
        // same Enter. .NET has had that change already.
        if (e.isTrusted && raisedOnEnter) {
            e.stopImmediatePropagation();
            return;
        }

        committed = bad;
    });

    const commit = () => {
        if (bad === committed || !input.isConnected) return false;

        input.dispatchEvent(new Event('change', { bubbles: true }));
        return true;
    };

    input.addEventListener('blur', commit);
    // On keydown, because the browser submits the form before the key is released.
    input.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' && commit()) raisedOnEnter = true;
    });
    input.addEventListener('keyup', (e) => {
        if (e.key === 'Enter') raisedOnEnter = false;
    });

    input._maviForgetBadInput = () => {
        // Only unreadable text is emptied: a value the component has written since stays.
        if (input.validity.badInput) input.value = '';
        committed = bad;
    };
}

export function clearBadInput(input) {
    input?._maviForgetBadInput?.();
}
