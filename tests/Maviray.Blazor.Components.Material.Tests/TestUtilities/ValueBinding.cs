using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;

#pragma warning disable BL0006 // The render tree types are the only place this declaration can be read.

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     bUnit holds no DOM, so it cannot show the text a user left in an input. What makes Blazor write the rendered
///     value over that text, even when the value renders the same as before, is an <c>onchange</c> handler declared to
///     update the element's value, which <c>@bind</c> does. This reads that declaration from the render tree.
/// </summary>
internal static class ValueBinding
{
    public static bool ChangeUpdatesValue(Renderer renderer, int componentId)
    {
        var read = typeof(Renderer).GetMethod("GetCurrentRenderTreeFrames", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var frames = (ArrayRange<RenderTreeFrame>)read.Invoke(renderer, [componentId])!;

        return frames.Array.Take(frames.Count).Any(frame =>
            frame is { FrameType: RenderTreeFrameType.Attribute, AttributeName: "onchange", AttributeEventUpdatesAttributeName: "value" });
    }
}
