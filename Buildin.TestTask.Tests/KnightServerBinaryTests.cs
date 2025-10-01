namespace Buildin.TestTask.Tests;

using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

public class KnightServerBinaryTests
{
    private const string BinaryPath = "Buildin.TestTask"; // Adjust path as needed
    
    [Theory]
    [InlineData("a1", "b3", new[] { "a1", "b3" })]
    [InlineData("a1", "c2", new[] { "a1", "c2" })]
    [InlineData("a1", "a1", new[] { "a1" })]
    [InlineData("a1", "h8", new[] { "a1", "c2", "e3", "g4", "h6", "f7", "h8" })]
    public async Task PostShortestPath_ValidRequest_ReturnsExpectedPath(string from, string to, string[] expected)
    {
        var response = await ExecuteTest(from, to);
        
        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadAsStringAsync();
        var responseObj = JsonSerializer.Deserialize<string[]>(responseBody);
        
        Assert.Equal(expected, responseObj);
    }

    private async Task<HttpResponseMessage> ExecuteTest(string from, string to)
    {
        var timeoutMs = 10000;
        int port = GetFreePort();
        using var process = StartServerProcess(port);

        var requestJson = JsonSerializer.Serialize(new { from, to });
        var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        HttpResponseMessage? response = null;
        
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                using var client = new HttpClient();
                
                response = await client.PostAsync($"http://127.0.0.1:{port}/", content);
                break;
            }
            catch
            {
                await Task.Delay(100);
            }
        }

        if (sw.ElapsedMilliseconds >= timeoutMs || response == null)
        {
            process.Kill();
            throw new TimeoutException("Server did not start in time.");
        }

        process.Kill();
        
        return response;
    }

    [Theory]
    [InlineData("z9", "a1", "Incorrect column: z")]
    [InlineData("a1", "z9", "Incorrect column: z")]
    public async Task PostShortestPath_InvalidRequest_ReturnsError(string from, string to, string expected)
    {
        var response = await ExecuteTest(from, to);

        Assert.Throws<HttpRequestException>(() => response.EnsureSuccessStatusCode());
        
        var responseBody = await response.Content.ReadAsStringAsync();
        var responseObj = JsonSerializer.Deserialize<ErrorDto>(responseBody);

        Assert.Equal(expected, responseObj?.error);
    }

    private static Process StartServerProcess(int port)
    {
        var psi = new ProcessStartInfo
        {
            FileName = BinaryPath,
            Arguments = $"--port {port}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        return Process.Start(psi);
    }

    private static int GetFreePort()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private class ResponseDto
    {
        public string[] path { get; set; }
    }

    private class ErrorDto
    {
        public string error { get; set; }
    }
}
