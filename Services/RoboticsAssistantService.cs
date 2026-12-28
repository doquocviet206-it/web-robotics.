using System.Text;
using System.Text.Json;

namespace web_robotics.Services;

public record ChatTurn(string Role, string Text);
public record ChatSource(string Title, string Url, string Excerpt);

public class ChatbotResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> RelatedLinks { get; set; } = [];
    public List<string> Suggestions { get; set; } = [];
    public List<ChatSource> Sources { get; set; } = [];
    public string Mode { get; set; } = "local";
}

public class RoboticsAssistantService(
    RoboticsChatKnowledge knowledge,
    GeminiChatClient gemini,
    IConfiguration configuration,
    ILogger<RoboticsAssistantService> logger)
{
    public async Task<ChatbotResponse> ReplyAsync(string message, IReadOnlyList<ChatTurn> history,
        Func<string, Task>? onDelta, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var answer = knowledge.Search(message, history);
        if (!gemini.IsConfigured) return answer;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(
            configuration.GetValue("Chatbot:Gemini:TimeoutSeconds", 25), 1, 90)));
        var text = new StringBuilder();
        try
        {
            await foreach (var delta in gemini.StreamAsync(message, history, answer.Sources, timeout.Token))
            {
                text.Append(delta);
                if (onDelta != null) await onDelta(delta);
            }

            if (text.ToString().Trim() is { Length: > 0 } reply)
            {
                answer.Reply = reply;
                answer.Mode = "gemini";
            }
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
            error is HttpRequestException or IOException or InvalidDataException or JsonException or OperationCanceledException)
        {
            // Do not log prompts, model responses, credentials or the upstream response body.
            logger.LogWarning("Gemini request failed ({Reason}). Using RoboLab search.", error.GetType().Name);
        }

        // The final response replaces any partial text if the upstream stream failed.
        return answer;
    }
}
