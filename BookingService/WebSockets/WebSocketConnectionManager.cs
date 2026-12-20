
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace BookingService.WebSockets;

public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<string,
        ConcurrentDictionary<Guid, WebSocket>> _connections = new();

    public Guid AddConnection(string resourceId, WebSocket socket)
    {
        var connectionId = Guid.NewGuid();

        var resourceConnections = _connections.GetOrAdd(
            resourceId,
            _ => new ConcurrentDictionary<Guid, WebSocket>()
        );

        resourceConnections.TryAdd(connectionId, socket);

        return connectionId;
    }

    public void RemoveConnection(string resourceId, Guid connectionId)
    {
        if (_connections.TryGetValue(resourceId, out var connections))
        {
            connections.TryRemove(connectionId, out _);

            if (connections.IsEmpty)
            {
                _connections.TryRemove(resourceId, out _);
            }
        }
    }

    public async Task BroadcastAsync(string resourceId, object message)
    {
        if (!_connections.TryGetValue(resourceId, out var connections))
            return;

        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);

        foreach (var connection in connections)
        {
            var socket = connection.Value;

            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
        }
    }
}
