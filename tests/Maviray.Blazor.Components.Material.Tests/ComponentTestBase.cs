using Maviray.Blazor.Components.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests;

/// <summary>
///     Base class for all component tests that provides common setup and services.
/// </summary>
public abstract class ComponentTestBase : BunitContext
{
    // Long enough for the start of a run on a busy machine, when every thread is taken and a timer or a queued render
    // waits for one. A passing test doesn't wait for it.
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(15);

    static ComponentTestBase()
    {
        DefaultWaitTimeout = WaitLimit;
    }

    protected ComponentTestBase()
    {
        // Register required services for all Maviray components
        Services.AddMaviComponents();

        Services.AddLogging();
    }

    /// <summary>
    ///     Runs <paramref name="assertion" /> until it passes, for up to <see cref="WaitLimit" />, then lets its failure through.
    ///     bUnit's own <c>WaitForAssertion</c> checks again only after a render, and work that ends off the renderer, such
    ///     as a toast's timer calling <c>OnClose</c>, may not render anything.
    /// </summary>
    protected static void WaitForAssertion(Action assertion)
    {
        var deadline = DateTime.UtcNow + WaitLimit;

        while (true)
        {
            try
            {
                assertion();
                return;
            }
            catch when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(10);
            }
        }
    }
}