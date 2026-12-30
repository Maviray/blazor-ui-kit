// A checkbox shows as partly checked, also to a screen reader, only through this property. A click clears it.
export function setIndeterminate(input, indeterminate) {
    if (input) {
        input.indeterminate = indeterminate;
    }
}
