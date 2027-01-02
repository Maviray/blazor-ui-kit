using Microsoft.AspNetCore.Components;

namespace Maviray.Blazor.Components.Samples.Material.Client.Pages;

public class SamplePageBase : ComponentBase
{
    [Inject]
    private ILoggerFactory? LoggerFactory { get; set; }

    protected ILogger? Logger => field ??= LoggerFactory?.CreateLogger(GetType());
}