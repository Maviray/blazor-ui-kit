using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The small script of the number input's integer types: it reports text the browser cannot read, which a number
///     input hides behind an empty value. It loads and fails like every <see cref="ScriptModule" />: a failure is
///     passed to <paramref name="onFailure" /> and never escapes, and a failed import is not kept.
/// </summary>
internal sealed class NumberInputScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviNumberInputJsInterop.js";
}
