using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Core.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

public class MaviButtonBase : MaviAttributesComponent
{
    [Parameter]
    public override string? Id { get; set; } = $"button_{Guid.NewGuid()}";

    [Parameter]
    public ButtonRole ButtonRole { get; set; }

    [Parameter]
    public ThemeColorScheme ThemeColorScheme { get; set; }

    [Parameter]
    public ElementSize ElementSize { get; set; }

    [Parameter]
    public TextTransform TextTransform { get; set; }

    [Parameter]
    public ElementVariant ElementVariant { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<MouseClickEventArgs> OnClick { get; set; }

    protected string Role => ButtonRole.ToString().ToLowerInvariant();

    protected bool IsLoading { get; set; }

    /// <summary>
    ///     The button's <c>aria-disabled</c>. A running button isn't <c>disabled</c>, which would take the focus from it.
    /// </summary>
    protected object? AriaDisabled => IsLoading ? "true" : AdditionalAttributes.GetValueOrDefault("aria-disabled");

    /// <summary>
    ///     Whether a click on the button has no default action, such as submitting or resetting its form.
    /// </summary>
    protected bool PreventsDefault =>
        _preventsRepeatedClicks ||
        // The name under which an app's own @onclick:preventDefault arrives
        AdditionalAttributes.GetValueOrDefault("__internal_preventDefault_onclick") is true;

    private bool _preventsRepeatedClicks;

    protected async Task HandleButtonClick(MouseEventArgs args)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        if (OnClick.HasDelegate)
        {
            if (IsLoading)
            {
                return;
            }

            IsLoading = true;
            StateHasChanged();

            try
            {
                var customArgs = new MouseClickEventArgs(Id, args);

                var click = OnClick.InvokeAsync(customArgs);

                if (!click.IsCompleted)
                {
                    // In WebAssembly a render takes effect at once, and the browser looks for preventDefault only after
                    // the handlers ran: set any earlier, it would cancel the action of this very click.
                    await Task.Yield();
                    _preventsRepeatedClicks = true;
                    StateHasChanged();
                }

                await click;
            }
            finally
            {
                IsLoading = false;
                _preventsRepeatedClicks = false;
                StateHasChanged();
            }
        }
    }
}