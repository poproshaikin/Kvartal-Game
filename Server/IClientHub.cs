using System.Net.WebSockets;

namespace Kvartal.Server;

public interface IClientHub
{
    /// <summary>Feeds a connected client until it disconnects.</summary>
    Task Serve(WebSocket socket, CancellationToken cancel);

    /// <summary>Queues a message for every client. Never waits for them.</summary>
    void Broadcast(byte[] message);
}
