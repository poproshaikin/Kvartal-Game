using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Kvartal.Server;

public sealed class WebSocketClientHub : IClientHub
{
    private readonly ConcurrentDictionary<Channel<byte[]>, bool> _clients = new();

    public async Task Serve(WebSocket socket, CancellationToken cancel)
    {
        // A slow client skips old snapshots instead of piling them up or stalling the game.
        var queue = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        _clients.TryAdd(queue, true);

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var sending = Send(socket, queue.Reader, stop.Token);
        var receiving = Receive(socket, stop.Token);
        try
        {
            await Task.WhenAny(sending, receiving);
            await stop.CancelAsync();
            await Task.WhenAll(sending, receiving);
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException)
        {
            // The client went away or the server is shutting down.
        }
        finally
        {
            _clients.TryRemove(queue, out _);
        }
    }

    public void Broadcast(byte[] message)
    {
        foreach (var queue in _clients.Keys)
        {
            queue.Writer.TryWrite(message);
        }
    }

    private static async Task Send(WebSocket socket, ChannelReader<byte[]> queue, CancellationToken cancel)
    {
        await foreach (var message in queue.ReadAllAsync(cancel))
        {
            await socket.SendAsync(message, WebSocketMessageType.Text, endOfMessage: true, cancel);
        }
    }

    // There are no commands yet: reading is only needed to notice that the client has closed.
    private static async Task Receive(WebSocket socket, CancellationToken cancel)
    {
        var buffer = new byte[1024];
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer.AsMemory(), cancel);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return;
            }
        }
    }
}
