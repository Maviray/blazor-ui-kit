using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     Whether a number input holds text the browser cannot read. Such an input reports an empty value, so only the
///     script of <see cref="NumberInputScript" /> can tell it from an empty field; it reports here, ahead of the
///     input's own events.
/// </summary>
internal sealed class BadInputState
{
    public bool IsBad { get; private set; }

    [JSInvokable]
    public void Set(bool isBad) => IsBad = isBad;
}
