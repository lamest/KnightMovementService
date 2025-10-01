using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Buildin.TestTask.Domain;
using NSubstitute;
using Xunit;

namespace Buildin.TestTask.Tests;

public class SimpleRawHttpServer_HttpClientTests
{
    [Fact]
    public async Task PostJson_ReturnsOk()
    {
        var ip = IPAddress.Loopback;
        var port = GetFreePort();
        var server = new Services.SimpleRawHttpServer(ip, port, Substitute.For<IKnightMovement>(),
            Substitute.For<IChessPosition>());
        using var cts = new CancellationTokenSource(10000);

        var serverTask = server.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token); // Give server time to start

        using var client = new HttpClient();
        
        var from = "a1";
        var to = "b3";
        string[] expected = ["a1", "b3"];
        
        var requestJson = JsonSerializer.Serialize(new { from, to });
        var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
        var response = await client.PostAsync($"http://{ip}:{port}/", content, cts.Token);

        var responseBody = await response.Content.ReadAsStringAsync(cts.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"status\":\"ok\"", responseBody);

        await cts.CancelAsync();

        try
        {
            await serverTask;
        }
        catch (OperationCanceledException)
        {
        }
    }

    [Fact]
    public async Task GetMethod_Returns405()
    {
        var ip = IPAddress.Loopback;
        var port = GetFreePort();
        var server = new Services.SimpleRawHttpServer(ip, port, Substitute.For<IKnightMovement>(),
            Substitute.For<IChessPosition>());
        using var cts = new CancellationTokenSource(10000);

        var serverTask = server.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        using var client = new HttpClient();
        var response = await client.GetAsync($"http://{ip}:{port}/", cts.Token);

        var responseBody = await response.Content.ReadAsStringAsync(cts.Token);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Contains("Only POST supported", responseBody);

        await cts.CancelAsync();

        try
        {
            await serverTask;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}