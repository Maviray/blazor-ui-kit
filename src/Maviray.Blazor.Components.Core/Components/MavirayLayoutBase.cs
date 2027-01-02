using Maviray.Blazor.Components.Core.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Maviray.Blazor.Components.Core.Components;

public class MavirayLayoutBase : LayoutComponentBase
{
    [Inject]
    protected ICircuitStateService? CircuitStateService { get; set; }

    [Inject]
    protected NavigationManager? NavigationManager { get; set; }

    [Inject]
    private ILoggerFactory? LoggerFactory { get; set; }

    protected ILogger? Logger => field ??= LoggerFactory?.CreateLogger(GetType());
}