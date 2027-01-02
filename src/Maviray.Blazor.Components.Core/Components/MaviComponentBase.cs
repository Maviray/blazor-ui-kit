using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Options;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Maviray.Blazor.Components.Core.Components;

public abstract class MaviComponentBase : ComponentBase
{
    protected bool EnableLifeCycleLogging { get; private set; }

    [Inject]
    private ILoggerFactory? LoggerFactory { get; set; }

    [Inject]
    protected IMaviComponentOptions? ComponentOptions { get; set; }

    protected ILogger? Logger => field ??= LoggerFactory?.CreateLogger(GetType());

    /// <summary>
    ///     The id of the component's element. While it's null or blank, the component uses an id of its own, which it
    ///     generates once.
    /// </summary>
    [Parameter]
    public virtual string? Id
    {
        get => string.IsNullOrWhiteSpace(field) ? GeneratedId : field;
        set;
    }

    private string GeneratedId => field ??= $"{IdPrefix}{Guid.NewGuid()}";

    /// <summary>
    ///     What the generated <see cref="Id" /> starts with.
    /// </summary>
    protected virtual string IdPrefix => string.Empty;

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public string? Title { get; set; }

    protected bool HasRendered { get; private set; }

    protected override void OnInitialized()
    {
        base.OnInitialized();

        if (ComponentOptions != null)
        {
            EnableLifeCycleLogging = ComponentOptions.EnableLifecycleLogging;
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        base.OnAfterRender(firstRender);

        if (firstRender)
        {
            HasRendered = true;
        }
    }
}