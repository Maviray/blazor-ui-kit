namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

/// <summary>
///     A component with a fractional default, to check that defaults don't follow the current culture.
/// </summary>
public class HalfScaleComponent : ComponentBase
{
    [Parameter]
    public double Scale { get; set; } = 0.5;
}
