using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Samples.Material.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Samples.Material.Tests;

/// <summary>
///     Base class for the sample app's tests, with the services its pages and components need.
/// </summary>
public abstract class SampleTestBase : BunitContext
{
    protected SampleTestBase()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        Services.AddMaviComponents();
        Services.AddLogging();
        Services.AddScoped<ICircuitStateService, SampleCircuitStateService>();
    }
}
