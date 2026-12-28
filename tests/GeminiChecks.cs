#:project ..
#:property TargetFramework=net10.0
#:property PublishAot=false

// Run with dotnet run --file tests/GeminiChecks.cs. No network, API key or database required.
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using web_robotics.Services;

const string first = """
    data: {"candidates":[{"content":{"parts":[{"thought":true,"text":"private"},{"text":"Chào "}]}}]}
    """ + "\r\n\r\n";
const string last = """
    data: {"candidates":[
    data: {"content":{"parts":[{"text":"bạn 🤖"}]},"finishReason":"STOP"}]}
    """ + "\n\n";

var parts = await ReadAsync(": ping\r\n" + first + last);
if (!parts.SequenceEqual(["Chào ", "bạn 🤖"]))
    throw new Exception("Expected two visible text deltas in order, with Vietnamese and emoji intact.");

await Reject<InvalidDataException>("truncated stream", first);
await Reject<InvalidDataException>("blocked reply", first + last.Replace("STOP", "SAFETY"));
await Reject<InvalidDataException>("token limit", first + last.Replace("STOP", "MAX_TOKENS"));
await Reject<InvalidDataException>("blocked prompt", "data: {\"promptFeedback\":{\"blockReason\":\"OTHER\"}}\n\n");
await Reject<InvalidDataException>("error payload", "data: {\"error\":{}}\n\n");
await Reject<InvalidDataException>("unbounded event", "data: " + new string('a', 1024 * 1024));
await Reject<InvalidDataException>("oversized reply", last.Replace("bạn 🤖", new string('a', 12001)));
await Reject<JsonException>("malformed JSON", "data: {\n\n");
await Reject<HttpRequestException>("rate limit", "", HttpStatusCode.TooManyRequests);
await Reject<OperationCanceledException>("cancellation", first + last, token: new CancellationToken(true));
Console.WriteLine("Gemini request and streaming checks passed.");

static async Task Reject<T>(string label, string events, HttpStatusCode status = HttpStatusCode.OK,
    CancellationToken token = default) where T : Exception
{
    try { await ReadAsync(events, status, token); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name} for {label}.");
}

static async Task<List<string>> ReadAsync(string events, HttpStatusCode status = HttpStatusCode.OK,
    CancellationToken token = default)
{
    var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["GEMINI_API_KEY"] = "test-key",
        ["Chatbot:Gemini:Model"] = "test-model"
    }).Build();
    using var http = new HttpClient(new FakeGemini(events, status));
    var client = new GeminiChatClient(http, config);
    ChatTurn[] history = [new("user", "AGV"), new("model", "Xe tự hành")];
    ChatSource[] sources = [new("AGV", "/Projects", "Dữ liệu thử")];
    var deltas = new List<string>();
    await foreach (var text in client.StreamAsync("Cảm biến?", history, sources, token))
        deltas.Add(text);
    return deltas;
}

sealed class FakeGemini(string events, HttpStatusCode status) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.Method != HttpMethod.Post ||
            request.RequestUri?.AbsoluteUri != "https://generativelanguage.googleapis.com/v1beta/models/test-model:streamGenerateContent?alt=sse" ||
            request.Headers.GetValues("x-goog-api-key").Single() != "test-key")
            throw new Exception("Unexpected endpoint or API key handling.");

        using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var turns = json.RootElement.GetProperty("contents");
        var instruction = json.RootElement.GetProperty("systemInstruction").ToString();
        if (turns.GetArrayLength() != 3 || turns[0].GetProperty("role").GetString() != "user" ||
            turns[1].GetProperty("role").GetString() != "model" || turns[2].GetProperty("role").GetString() != "user" ||
            turns[1].GetProperty("parts")[0].GetProperty("text").GetString() != "Xe tự hành" ||
            !turns[2].GetProperty("parts")[0].GetProperty("text").GetString()!.Contains("Dữ liệu thử") ||
            turns[2].GetProperty("parts")[1].GetProperty("text").GetString() != "Cảm biến?" ||
            instruction.Contains("AGV"))
            throw new Exception("History, question or retrieved evidence was misplaced.");

        return new HttpResponseMessage(status) { Content = new StreamContent(new Fragments(Encoding.UTF8.GetBytes(events))) };
    }

    // Force newlines, JSON and multibyte characters to cross independent network reads.
    private sealed class Fragments(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default) =>
            base.ReadAsync(buffer[..Math.Min(3, buffer.Length)], token);
    }
}
