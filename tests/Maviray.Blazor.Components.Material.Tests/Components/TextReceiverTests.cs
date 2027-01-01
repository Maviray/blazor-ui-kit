using System.Text;
using Maviray.Blazor.Components.Material.Components.Interop;

namespace Maviray.Blazor.Components.Material.Tests.Components;

public class TextReceiverTests
{
    private readonly List<string?> _received = [];
    private readonly TextReceiver _receiver;

    public TextReceiverTests()
    {
        _receiver = new TextReceiver(text =>
        {
            _received.Add(text);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Parts_AreJoined_AlsoInsideACharacter()
    {
        var bytes = Encoding.UTF8.GetBytes("a\u20ac\U0001F600z");

        foreach (var part in bytes[..^1])
        {
            await _receiver.ReceiveAsync([part], false);
        }

        _received.Should().BeEmpty();

        await _receiver.ReceiveAsync(bytes[^1..], true);

        _received.Should().Equal("a\u20ac\U0001F600z");
    }

    [Fact]
    public async Task NextText_StartsAfresh()
    {
        await _receiver.ReceiveAsync("first"u8.ToArray(), true);
        await _receiver.ReceiveAsync("second"u8.ToArray(), true);
        await _receiver.ReceiveAsync([], true);

        _received.Should().Equal("first", "second", string.Empty);
    }

    [Fact]
    public async Task TextOverTheLimit_IsDropped_AndTheNextOneArrives()
    {
        var part = new byte[TextReceiver.MAX_BYTES / 4];
        for (var i = 0; i < 4; i++)
        {
            await _receiver.ReceiveAsync(part, false);
        }

        await _receiver.ReceiveAsync([1], true);
        await _receiver.ReceiveAsync("next"u8.ToArray(), true);

        _received.Should().Equal(null, "next");
    }
}
