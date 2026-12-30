using System.Text;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>Text a script hands to .NET as a stream.</summary>
internal sealed class TextStreamReference(string text) : IJSStreamReference
{
    private readonly byte[] _bytes = Encoding.UTF8.GetBytes(text);

    public long Length => _bytes.Length;

    public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
        _bytes.Length > maxAllowedSize
            ? throw new ArgumentOutOfRangeException(nameof(maxAllowedSize), "The text is larger than the reader allows.")
            : ValueTask.FromResult<Stream>(new MemoryStream(_bytes, false));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
