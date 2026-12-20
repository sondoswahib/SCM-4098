using System.Net.WebSockets;
using System.Text;
using BookingService.WebSockets;
using Xunit;

namespace SCM4098.Tests;

public class WebSocketTests
{
    [Fact]
    public async Task BroadcastAsync_SendsMessageToSubscribedClient()
    {
        var manager = new WebSocketConnectionManager();
        var socket = new MockWebSocket();

        manager.AddConnection("4098-R1", socket);

        await manager.BroadcastAsync("4098-R1", new
        {
            type = "booking-created",
            resourceId = "4098-R1"
        });

        Assert.Single(socket.SentMessages);
        Assert.Contains("booking-created", socket.SentMessages[0]);
        Assert.Contains("4098-R1", socket.SentMessages[0]);
    }

    [Fact]
    public async Task BroadcastAsync_UnknownResource_DoesNotSendMessage()
    {
        var manager = new WebSocketConnectionManager();
        var socket = new MockWebSocket();

        manager.AddConnection("4098-R1", socket);

        await manager.BroadcastAsync("4098-R2", new
        {
            type = "booking-created"
        });

        Assert.Empty(socket.SentMessages);
    }
}

public class MockWebSocket : WebSocket
{
    public List<string> SentMessages { get; } = new();

    public override WebSocketState State => WebSocketState.Open;
    public override WebSocketCloseStatus? CloseStatus => null;
    public override string? CloseStatusDescription => null;
    public override string? SubProtocol => null;

    public override void Abort() { }
   public override Task CloseOutputAsync(
    WebSocketCloseStatus closeStatus,
    string? statusDescription,
    CancellationToken cancellationToken) => Task.CompletedTask;
    public override Task CloseAsync(
        WebSocketCloseStatus closeStatus,
        string? statusDescription,
        CancellationToken cancellationToken) => Task.CompletedTask;

    public override void Dispose() { }

    public override Task<WebSocketReceiveResult> ReceiveAsync(
        ArraySegment<byte> buffer,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public override Task SendAsync(
        ArraySegment<byte> buffer,
        WebSocketMessageType messageType,
        bool endOfMessage,
        CancellationToken cancellationToken)
    {
        SentMessages.Add(Encoding.UTF8.GetString(buffer));
        return Task.CompletedTask;
    }
}