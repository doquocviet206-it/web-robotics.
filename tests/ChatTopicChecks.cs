#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// Run from the repository root with dotnet run --file tests/ChatTopicChecks.cs.
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using web_robotics.Controllers;
using web_robotics.Data;
using web_robotics.Services;

var config = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json").Build();
config["Chatbot:Gemini:ApiKey"] = "test-key";
var topics = new ChatTopicFilter(config);
var handler = new RecordingGemini();
using var http = new HttpClient(handler);
using var db = new RoboticsDbContext(new DbContextOptionsBuilder<RoboticsDbContext>()
    .UseSqlite("Data Source=:memory:").Options);
var data = new RoboticsDataService(db);
var service = new RoboticsAssistantService(new RoboticsChatKnowledge(data, config, topics: topics),
    new GeminiChatClient(http, config), config, NullLogger<RoboticsAssistantService>.Instance);
ChatTurn[] project = [new("user", "Robot AGV hoạt động thế nào?"), new("model", "Xe tự hành")];
ChatTurn[] unrelated = [new("user", "1 + 1"), new("model", "Robot trả lời 2")];

// No tables yet. A rejected request must never reach search, streaming or Gemini.
foreach (var accept in new[] { "application/json", "text/event-stream" })
{
    var context = new DefaultHttpContext();
    context.Request.Headers.Accept = accept;
    using var body = new MemoryStream();
    context.Response.Body = body;
    var controller = new SearchController(service, data) { ControllerContext = new() { HttpContext = context } };
    var response = await controller.Chat(new ChatRequest { Message = "1 + 1", History = [.. project] }, config, default);
    string payload;
    if (accept == "text/event-stream")
    {
        var events = System.Text.Encoding.UTF8.GetString(body.ToArray()).Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        if (response is not EmptyResult || events.Length != 1 || !events[0].StartsWith("data: "))
            throw new Exception("Expected a single SSE event.");
        payload = events[0]["data: ".Length..];
    }
    else payload = JsonSerializer.Serialize(((JsonResult)response).Value, JsonSerializerOptions.Web);
    using var json = JsonDocument.Parse(payload);
    var done = json.RootElement;
    if (done.GetProperty("type").GetString() != "done" || done.GetProperty("mode").GetString() != "out_of_scope" ||
        done.GetProperty("sources").GetArrayLength() != 0 || done.GetProperty("relatedLinks").GetArrayLength() != 0 ||
        !done.GetProperty("reply").GetString()!.Contains("chỉ hỗ trợ"))
        throw new Exception($"Unexpected response for {accept}.");
}

// The published catalog can extend the configured vocabulary.
await db.Database.OpenConnectionAsync();
await db.Database.EnsureCreatedAsync();
foreach (var message in new[] { "1 + 1 = ?", "Ai thắng World Cup?", "Xin chào, chỉ cách nấu phở",
    "collaboration", "microservice", "robot123", "Tài liệu nấu ăn", "Ai phụ trách 1 + 1?", "???" })
{
    if (topics.LocalReply(message, true) is not { Mode: "local", Suggestions.Count: > 0 })
        throw new Exception($"The keyword filter accepted {message}");
    var result = await service.ReplyAsync(message, project, _ => throw new Exception("Unexpected delta"), default);
    if (result.Mode != "out_of_scope" || !result.Reply.Contains("chỉ hỗ trợ") || result.Sources.Count != 0 ||
        result.RelatedLinks.Count != 0 || result.Suggestions.Count != 0)
        throw new Exception($"Expected a local refusal for {message}");
}
var greeting = await service.ReplyAsync("Xin chào!", [], null, default);
var noContext = await service.ReplyAsync("Ai phụ trách?", unrelated, null, default);
if (!greeting.Reply.StartsWith("Chào bạn") || !noContext.Reply.Contains("chỉ hỗ trợ") || handler.Calls != 0)
    throw new Exception("Small talk or unrelated history reached Gemini.");

foreach (var message in new[] { "Robot AGV hoạt động thế nào?", "Filmbot dùng để làm gì?", "SLAM là gì?",
    "EKF", "I2C",
    "TỰ-ĐỘNG HÓA", "cam bien", "ROS 2?", "Platform OIA", "Tái tạo 3D" })
{
    var result = await service.ReplyAsync(message, unrelated, null, default);
    if (result.Mode != "gemini" || handler.Turns.Length != 1 || handler.Turns[0] != message)
        throw new Exception($"Expected only the current question for {message}");
}
// Menu questions now return verified local links instead of generated text.
foreach (var (message, url) in new[] { ("Tìm tài liệu của Lab ở đâu?", "/Docs"), ("Các dự án", "/Projects"),
    ("Bài viết mới nhất", "/Knowledge"), ("Blog Tuần", "/Knowledge"), ("TAI LIEU PHONG LAB", "/Docs") })
{
    var calls = handler.Calls;
    var result = await service.ReplyAsync(message, unrelated, null, default);
    if (result.Mode != "browse" || !result.RelatedLinks.Contains(url) || handler.Calls != calls)
        throw new Exception($"Expected local navigation for {message}");
}
var followUp = await service.ReplyAsync("Giải thích thêm", [.. project, .. unrelated], null, default);
if (followUp.Mode != "gemini" || !handler.Turns.SequenceEqual([project[0].Text, project[1].Text, "Giải thích thêm"]))
    throw new Exception("Expected a follow-up with just the relevant pair.");
Console.WriteLine("Chat topic checks passed.");

sealed class RecordingGemini : HttpMessageHandler
{
    public int Calls { get; private set; }
    public string[] Turns { get; private set; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        Turns = json.RootElement.GetProperty("contents").EnumerateArray()
            .Select(turn => turn.GetProperty("parts").EnumerateArray().Last().GetProperty("text").GetString()!).ToArray();
        const string reply = """data: {"candidates":[{"content":{"parts":[{"text":"OK"}]},"finishReason":"STOP"}]}""";
        return new() { Content = new StringContent(reply + "\n\n") };
    }
}
