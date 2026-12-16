
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace RentalService.Services;

public class RentalWebSocketManager
{
    private readonly ConcurrentDictionary<WebSocket, string> _connections = new();

    public async Task HandleConnectionAsync(WebSocket socket)
    {
        var buffer = new byte[4096];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                using var messageStream = new MemoryStream();

                WebSocketReceiveResult result;

                do
                {
                    result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        return;
                    }

                    messageStream.Write(buffer, 0, result.Count);

                } while (!result.EndOfMessage);

                string message = Encoding.UTF8.GetString(
                    messageStream.ToArray());

                await HandleMessageAsync(socket, message);
            }
        }
        catch (WebSocketException)
        {
            // The client disconnected unexpectedly.
        }
        finally
        {
            _connections.TryRemove(socket, out _);

            if (socket.State == WebSocketState.Open ||
                socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Connection closed",
                    CancellationToken.None);
            }
        }
    }

    private async Task HandleMessageAsync(
        WebSocket socket,
        string message)
    {
        try
        {
            using var document = JsonDocument.Parse(message);

            string? type = document.RootElement
                .GetProperty("type")
                .GetString();

            if (type == "subscribe")
            {
                string? resourceId = document.RootElement
                    .GetProperty("resourceId")
                    .GetString();

                if (string.IsNullOrWhiteSpace(resourceId))
                {
                    await SendJsonAsync(socket, new
                    {
                        type = "error",
                        message = "Resource ID is required."
                    });

                    return;
                }

                _connections[socket] = resourceId;

                await SendJsonAsync(socket, new
                {
                    type = "ack",
                    resourceId,
                    message = "Subscription successful"
                });

                return;
            }

            await SendJsonAsync(socket, new
            {
                type = "error",
                message = "Unsupported message type."
            });
        }
        catch (JsonException)
        {
            await SendJsonAsync(socket, new
            {
                type = "error",
                message = "Invalid JSON message."
            });
        }
        catch (KeyNotFoundException)
        {
            await SendJsonAsync(socket, new
            {
                type = "error",
                message = "Missing required JSON property."
            });
        }
    }

    public async Task NotifyResourceAsync(
        string resourceId,
        string transactionId,
        string eventType,
        long remainingCapacity)
    {
        var notification = new
        {
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        };

        var subscribers = _connections
            .Where(connection =>
                connection.Value == resourceId)
            .Select(connection => connection.Key)
            .ToList();

        foreach (var socket in subscribers)
        {
            if (socket.State == WebSocketState.Open)
            {
                await SendJsonAsync(socket, notification);
            }
        }
    }

    private static async Task SendJsonAsync(
        WebSocket socket,
        object data)
    {
        if (socket.State != WebSocketState.Open)
            return;

        string json = JsonSerializer.Serialize(data);

        byte[] bytes = Encoding.UTF8.GetBytes(json);

        await socket.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None);
    }
}
