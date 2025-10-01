// See https://aka.ms/new-console-template for more information

using System.Net;
using Buildin.TestTask.Domain;
using Buildin.TestTask.Services;

var port = 8080;
for (var i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--port" && int.TryParse(args[i + 1], out var parsedPort))
    {
        port = parsedPort;
        break;
    }
}

var position = new ChessPosition();
var server = new SimpleRawHttpServer(IPAddress.Loopback, port, new KnightMovement(position), position);
await server.StartAsync(CancellationToken.None);