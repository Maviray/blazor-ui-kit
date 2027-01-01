using System.Text;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Interop;

/// <summary>
///     Receives a text from a script in parts, since Blazor Server closes the connection on a message over 32 KB, the
///     default. The script sends all parts at once and messages keep their order, so the text is complete before .NET
///     handles the user's next click. A stream would have to be asked for first, and arrive after it.
///     <paramref name="onReceived" /> gets each complete text, or null for one over <see cref="MAX_BYTES" />, which is
///     dropped.
/// </summary>
internal sealed class TextReceiver(Func<string?, Task> onReceived)
{
    /// <summary>The most a text may hold in UTF-8, since the browser decides how much it sends.</summary>
    public const int MAX_BYTES = 64 * 1024 * 1024;

    private MemoryStream _bytes = new();
    private bool _isTooLarge;

    [JSInvokable]
    public async Task ReceiveAsync(byte[] part, bool isLast)
    {
        _isTooLarge = _isTooLarge || _bytes.Length + part.Length > MAX_BYTES;

        if (!_isTooLarge)
        {
            _bytes.Write(part);
        }

        if (!isLast)
        {
            return;
        }

        var text = _isTooLarge ? null : Encoding.UTF8.GetString(_bytes.GetBuffer(), 0, (int)_bytes.Length);

        // A new buffer, so a large text doesn't keep its memory until the next one.
        _bytes = new MemoryStream();
        _isTooLarge = false;

        await onReceived(text);
    }
}
