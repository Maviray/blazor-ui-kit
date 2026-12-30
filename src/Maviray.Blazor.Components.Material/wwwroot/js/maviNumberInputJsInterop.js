// A number input reports "" for text it cannot read, such as "1-2" or "1e". This tells the component when that is so.
// The browser fires no change event when the value was "" before as well, so one is raised when the field is left.
export function watchBadInput(input, state) {
    if (!input || !state) return;

    // Whether the text is unreadable now, and whether it was at the last change event.
    let bad = false;
    let committed = false;

    // Read while typing only: by the change event Chrome may have dropped a lone "-", and then calls the input valid.
    // These listeners run before Blazor's, which are on the document, so .NET knows before it gets the event.
    input.addEventListener('input', () => {
        const now = input.validity.badInput;

        if (now || bad) {
            bad = now;
            state.invokeMethodAsync('Set', now);
        }
    });

    input.addEventListener('change', () => committed = bad);

    const commit = () => {
        if (bad !== committed && input.isConnected) {
            input.dispatchEvent(new Event('change', { bubbles: true }));
        }
    };

    input.addEventListener('blur', commit);
    input.addEventListener('keyup', (e) => {
        if (e.key === 'Enter') commit();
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
