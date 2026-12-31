using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public interface IEnglishTranslator
{
    bool Available { get; }
    Task<string> TranslateAsync(string source, CancellationToken cancellationToken);
}

// Called under TranslationService's single inference lock. No network provider,
// model downloads or persistent system services are involved at request time.
public sealed class HunyuanTranslator(IConfiguration config, IHostEnvironment environment,
    ILogger<HunyuanTranslator> logger) : IEnglishTranslator, IDisposable
{
    private readonly string _directory = config["Translation:Directory"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RoboLab", "Translation");
    private readonly bool _enabled = config.GetValue("Translation:Enabled", environment.IsDevelopment());
    private string Executable => Path.Combine(_directory, "llama-b13837", "llama-server.exe");
    private string Model => Path.Combine(_directory, "Hunyuan-MT-7B.Q4_K_M.gguf");
    public bool Available => _enabled && File.Exists(Executable) && File.Exists(Model);

    private readonly HttpClient _http = new(new SocketsHttpHandler
    {
        UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(2)
    });
    private Process? _server;
    private Uri? _endpoint;
    private DateTime _retryAfter;

    private async Task<Uri> GetServerAsync(CancellationToken token)
    {
        if (_server is { HasExited: false } && _endpoint != null) return _endpoint;
        if (!Available || DateTime.UtcNow < _retryAfter)
            throw new InvalidOperationException("Local translation is unavailable.");

        _server?.Dispose();
        _endpoint = null;
        using var port = new TcpListener(IPAddress.Loopback, 0);
        port.Start();
        var address = new Uri($"http://127.0.0.1:{((IPEndPoint)port.LocalEndpoint).Port}/");
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var start = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = _directory,
            ArgumentList =
            {
                "-m", Model, "--host", "127.0.0.1", "--port", address.Port.ToString(),
                "--offline", "--no-webui", "--no-warmup", "--parallel", "1", "--ctx-size", "3072",
                "--gpu-layers", "auto", "--fit-target", "1024", "--sleep-idle-seconds", "120",
                "--log-disable"
            }
        };
        start.Environment["LLAMA_API_KEY"] = key;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        port.Stop();
        _server = Process.Start(start) ?? throw new InvalidOperationException("Could not launch llama-server.");
        try
        {
            using var loading = CancellationTokenSource.CreateLinkedTokenSource(token);
            loading.CancelAfter(TimeSpan.FromSeconds(60));
            while (!_server.HasExited)
            {
                // The first connection can start before llama-server binds the port.
                // A stuck probe must not consume the entire model startup allowance.
                using var probe = CancellationTokenSource.CreateLinkedTokenSource(loading.Token);
                probe.CancelAfter(TimeSpan.FromSeconds(2));
                try
                {
                    using var health = await _http.GetAsync(new Uri(address, "health"), probe.Token);
                    if (health.IsSuccessStatusCode)
                    {
                        logger.LogInformation("Local Hunyuan-MT-7B is ready.");
                        return _endpoint = new Uri(address, "v1/chat/completions");
                    }
                }
                catch (HttpRequestException) { /* still loading */ }
                catch (OperationCanceledException) when (!loading.IsCancellationRequested) { /* retry this probe */ }
                await Task.Delay(300, loading.Token);
            }
            throw new InvalidOperationException("llama-server exited during startup.");
        }
        catch
        {
            StopServer();
            if (!token.IsCancellationRequested) _retryAfter = DateTime.UtcNow.AddMinutes(1);
            throw;
        }
    }

    public async Task<string> TranslateAsync(string source, CancellationToken cancellationToken)
    {
        var uri = await GetServerAsync(cancellationToken);
        var result = new List<string>();
        // Limit both prompt and generation length. Prefer whole sentences.
        while (source.Length > 0)
        {
            var length = source.Length;
            if (length > 600)
            {
                var boundary = source.LastIndexOfAny(['.', '!', '?', ';'], 599, 360);
                length = boundary >= 0 ? boundary + 1 : source.LastIndexOf(' ', 599) + 1;
                if (length == 0) throw new InvalidDataException("Unsupported token length.");
            }
            var part = source[..length].Trim();
            source = source[length..].TrimStart();
            var prompt = "Translate the following segment into English, without additional explanation.\n\n" + part;
            using var response = await _http.PostAsJsonAsync(uri, new
            {
                messages = new[] { new { role = "user", content = prompt } },
                temperature = 0, max_tokens = Math.Clamp(part.Length + 32, 64, 640), stream = false
            }, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var choice = json.GetProperty("choices")[0];
            var output = choice.GetProperty("message").GetProperty("content").GetString()?.Trim();
            if (choice.GetProperty("finish_reason").GetString() != "stop" || string.IsNullOrWhiteSpace(output) ||
                output.Length > part.Length * 4 + 64 || Regex.IsMatch(output, @"[\u4e00-\u9fff]|<\|"))
                throw new InvalidDataException("Incomplete or invalid translation.");
            result.Add(output);
        }
        return string.Join(' ', result);
    }

    private void StopServer()
    {
        if (_server is null) return;
        try { if (!_server.HasExited) _server.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { /* already exited */ }
        finally { _server.Dispose(); _server = null; }
    }

    public void Dispose()
    {
        StopServer();
        _http.Dispose();
    }
}
