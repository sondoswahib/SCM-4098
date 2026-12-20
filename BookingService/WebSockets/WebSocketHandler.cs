
using BookingService.Clients;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace BookingService.WebSockets;

public class WebSocketHandler
{
    private readonly WebSocketConnectionManager _manager;
    private readonly ICapacityGrpcClient _capacityClient;
    private readonly IConfiguration _configuration;

    public WebSocketHandler(
        WebSocketConnectionManager manager,
        ICapacityGrpcClient capacityClient,
        IConfiguration configuration)
    {
        _manager = manager;
        _capacityClient = capacityClient;
        _configuration = configuration;
    }

    public async Task HandleAsync(HttpContext context)
    {
        // Validate JWT before accepting the connection
        var token = context.Request.Query["access_token"].ToString();

        if (string.IsNullOrWhiteSpace(token) || !ValidateToken(token))
        {
            context.Response.StatusCode = 401;
            return;
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();

        var buffer = new byte[4096];
        Guid connectionId = Guid.Empty;
        string? resourceId = null;

        try
        {
            var received = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None
            );

            if (received.MessageType != WebSocketMessageType.Text)
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "A JSON subscription message is required."
                });
                return;
            }

            using var document = JsonDocument.Parse(
                Encoding.UTF8.GetString(buffer, 0, received.Count)
            );

            if (!document.RootElement.TryGetProperty(
                "resourceId", out var resourceElement))
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "resourceId is required."
                });
                return;
            }

            resourceId = resourceElement.GetString();

            if (string.IsNullOrWhiteSpace(resourceId))
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "Invalid resourceId."
                });
                return;
            }

            var availability =
                await _capacityClient.GetAvailabilityAsync(resourceId);

            if (!availability.Success)
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "Invalid resource ID."
                });
                return;
            }

            connectionId = _manager.AddConnection(resourceId, socket);

            await SendAsync(socket, new
            {
                type = "subscribed",
                resourceId,
                message = "Subscription successful."
            });

            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );

                if (result.MessageType == WebSocketMessageType.Close)
                    break;
            }
        }
        catch (JsonException)
        {
            if (socket.State == WebSocketState.Open)
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "Invalid JSON."
                });
            }
        }
        catch (Exception)
        {
            if (socket.State == WebSocketState.Open)
            {
                await SendAsync(socket, new
                {
                    type = "error",
                    message = "Subscription failed."
                });
            }
        }
        finally
        {
            if (connectionId != Guid.Empty && resourceId != null)
            {
                _manager.RemoveConnection(resourceId, connectionId);
            }

            if (socket.State == WebSocketState.Open ||
                socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Connection closed",
                    CancellationToken.None
                );
            }
        }
    }

    private bool ValidateToken(string token)
    {
        try
        {
            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];
            var secretKey = _configuration["Jwt:SecretKey"];

            if (string.IsNullOrWhiteSpace(issuer) ||
                string.IsNullOrWhiteSpace(audience) ||
                string.IsNullOrWhiteSpace(secretKey))
                return false;

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey));

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,

                ValidateAudience = true,
                ValidAudience = audience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var handler = new JwtSecurityTokenHandler();

            handler.ValidateToken(token, parameters, out _);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static async Task SendAsync(WebSocket socket, object message)
    {
        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);

        await socket.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None
        );
    }
}
