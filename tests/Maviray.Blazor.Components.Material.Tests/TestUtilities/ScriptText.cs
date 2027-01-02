using System.Text;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>Stands in for a script that gives .NET a text, which it does in parts and through a receiver.</summary>
internal static class ScriptText
{
    private const int PART_BYTES = 24 * 1024;

    /// <summary>Plans a function that sends <paramref name="text" /> to the receiver it is called with, its last argument.</summary>
    public static JSRuntimeInvocationHandler SetupText(this BunitJSInterop script, string identifier, string text) =>
        script.SetupVoid(identifier, call =>
        {
            SendAsync(call.Arguments[^1], text).GetAwaiter().GetResult();
            return true;
        });

    /// <summary>Sends <paramref name="text" /> to a receiver that a script was given.</summary>
    public static async Task SendAsync(object? receiver, string text)
    {
        var target = ((DotNetObjectReference<TextReceiver>)receiver!).Value;
        var parts = Encoding.UTF8.GetBytes(text).Chunk(PART_BYTES).DefaultIfEmpty([]).ToArray();

        for (var i = 0; i < parts.Length; i++)
        {
            await target.ReceiveAsync(parts[i], i == parts.Length - 1);
        }
    }
}
