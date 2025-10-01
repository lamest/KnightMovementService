using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Buildin.TestTask.Domain;
using Buildin.TestTask.Dto;
using OneOf;
using OneOf.Types;

namespace Buildin.TestTask.Services;

public class SimpleRawHttpServer(IPAddress ip, int port, IKnightMovement knightMovement, IChessPosition chessPosition)
{
    private readonly Socket _listenSocket = new(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
    private static readonly int MaxConcurrency = Environment.ProcessorCount == 1 ? 1 : Environment.ProcessorCount - 1;
    private readonly Channel<Socket> _clientChannel = Channel.CreateBounded<Socket>(new BoundedChannelOptions(MaxConcurrency)
    {
        FullMode = BoundedChannelFullMode.Wait
    });

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _listenSocket.Bind(new IPEndPoint(ip, port));
        _listenSocket.Listen(backlog: 100);
        Console.WriteLine($"Server listening on {ip}:{port} ...");

        var workers = Enumerable.Range(0, MaxConcurrency)
            .Select(_ => Task.Run(() => WorkerAsync(cancellationToken), cancellationToken))
            .ToArray();
        
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await _listenSocket.AcceptAsync(cancellationToken);
            await _clientChannel.Writer.WriteAsync(client, cancellationToken);
        }
        
        _clientChannel.Writer.Complete();
        await Task.WhenAll(workers);
    }
    
    private async Task WorkerAsync(CancellationToken cancellationToken)
    {
        await foreach (var client in _clientChannel.Reader.ReadAllAsync(cancellationToken))
        {
            await HandleClientAsync(client);
        }
    }

    private async Task HandleClientAsync(Socket client)
    {
        Console.WriteLine("Client connected: " + client.RemoteEndPoint);

        try
        {
            (var headerBytes, var remaining) = await ReadHeadersAsync(client);
            await ProcessRequestAsync(client, headerBytes, remaining);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
            try
            {
                await SendErrorResponseAsync(client, 500, "Internal Server Error", ex.Message);
            }
            catch
            {
            }
        }
        finally
        {
            client.Dispose();
        }
    }

    private async Task<(byte[], byte[])> ReadHeadersAsync(Socket client)
    {
        var buffer = new byte[8192];
        var headerBytes = new List<byte>();

        while (true)
        {
            var got = await client.ReceiveAsync(buffer, SocketFlags.None);
            if (got == 0) throw new Exception("Connection closed before headers");

            headerBytes.AddRange(new ArraySegment<byte>(buffer, 0, got));
            var tmp = Encoding.UTF8.GetString(headerBytes.ToArray());

            var idx = tmp.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (idx >= 0)
            {
                var headerBytesLength = idx + 4;
                var headers = headerBytes.GetRange(0, headerBytesLength).ToArray();
                var remaining = headerBytes.GetRange(headerBytesLength, headerBytes.Count - headerBytesLength)
                    .ToArray();
                return (headers, remaining);
            }

            if (headerBytes.Count > 64 * 1024)
                throw new Exception("Headers too large");
        }
    }

    private async Task ProcessRequestAsync(Socket client, byte[] headerBytes, byte[] bodyAlreadyReceived)
    {
        var headerText = Encoding.UTF8.GetString(headerBytes);
        var lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
        if (lines.Length == 0)
        {
            await SendErrorResponseAsync(client, 400, "Bad Request", "Empty request");
            return;
        }

        var requestLine = lines[0].Split(' ');
        if (requestLine.Length < 3)
        {
            await SendErrorResponseAsync(client, 400, "Bad Request", "Malformed request");
            return;
        }

        var method = requestLine[0];
        var path = requestLine[1];

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrEmpty(lines[i])) break;
            var colon = lines[i].IndexOf(':');
            if (colon <= 0) continue;
            headers[lines[i][..colon].Trim()] = lines[i][(colon + 1)..].Trim();
        }

        if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            await SendErrorResponseAsync(client, 405, "Method Not Allowed", "Only POST supported");
            return;
        }

        if (!headers.TryGetValue("Content-Length", out var clVal) ||
            !int.TryParse(clVal, out var contentLength))
        {
            await SendErrorResponseAsync(client, 411, "Length Required", "Missing or invalid Content-Length");
            return;
        }

        if (!headers.TryGetValue("Content-Type", out var ct) ||
            !ct.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
        {
            await SendErrorResponseAsync(client, 415, "Unsupported Media Type", "Expecting application/json");
            return;
        }

        var body = new byte[contentLength];
        var already = Math.Min(bodyAlreadyReceived.Length, contentLength);
        if (already > 0) Array.Copy(bodyAlreadyReceived, 0, body, 0, already);

        var need = contentLength - already;
        var offset = already;
        while (need > 0)
        {
            var got = await client.ReceiveAsync(new ArraySegment<byte>(body, offset, need), SocketFlags.None);
            if (got == 0) throw new Exception("Connection closed during body read");
            offset += got;
            need -= got;
        }

        var json = Encoding.UTF8.GetString(body);
        Console.WriteLine($"POST {path}, body: {json}");

        var dtoOption = DeserializeDto(json);

        await dtoOption.Match<Task>(async dto =>
            {
                var answerOption = knightMovement.FindShortestPath(dto.From, dto.To);
                await answerOption.Match<Task>(
                    async answer =>
                    {
                        var answerJson = JsonSerializer.Serialize(answer, new JsonSerializerOptions { WriteIndented = true });
                        await SendJsonResponseAsync(client, 200, "OK", answerJson);
                    },
                    async error =>
                    {
                        await SendErrorResponseAsync(client, 400, "Bad Request", error.Value);
                    }
                );
            },
            async error =>
            {
                await SendErrorResponseAsync(client, 400, "Bad Request", error.Value);
            });

        var responseJson = $"{{\"status\":\"ok\",\"len\":{contentLength}}}";
        await SendJsonResponseAsync(client, 200, "OK", responseJson);
    }

    private OneOf<TaskDto, Error<string>> DeserializeDto(string json)
    {
        TaskDto? move;
        try
        {
            move = JsonSerializer.Deserialize<TaskDto>(json);
        }
        catch (JsonException ex)
        {
            return new Error<string>("Invalid JSON structure");
        }

        if (move?.From == null || move.To == null)
        {
            return new Error<string>("Invalid JSON structure");
        }

        var fromValidation = chessPosition.IsValid(move.From);
        var toValidation = chessPosition.IsValid(move.To);
        if (fromValidation.IsT1)
        {
            return fromValidation.AsT1;
        }

        if (toValidation.IsT1)
        {
            return toValidation.AsT1;
        }

        return move;
    }

    private async Task SendErrorResponseAsync(Socket client, int code, string reason, string message)
    {
        var json = $"{{\"error\":\"{Escape(message)}\"}}";
        await SendJsonResponseAsync(client, code, reason, json);
    }

    private async Task SendJsonResponseAsync(Socket client, int code, string reason, string json)
    {
        var body = Encoding.UTF8.GetBytes(json);
        var headers =
            $"HTTP/1.1 {code} {reason}\r\n" +
            "Content-Type: application/json; charset=utf-8\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Connection: close\r\n\r\n";

        var headerBytes = Encoding.UTF8.GetBytes(headers);
        await client.SendAsync(headerBytes, SocketFlags.None);
        await client.SendAsync(body, SocketFlags.None);
    }

    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}