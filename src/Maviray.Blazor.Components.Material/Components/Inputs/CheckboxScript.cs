using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The small script of <c>MaviCheckbox</c>: it sets the native input's <c>indeterminate</c> property, which no
///     attribute can. It loads and fails like every <see cref="ScriptModule" />: a failure is passed to
///     <paramref name="onFailure" /> and never escapes, and a failed import is not kept.
/// </summary>
internal sealed class CheckboxScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviCheckboxJsInterop.js";
}
