using System.Text;
using System.Text.Json;

namespace web_robotics.Services;

public record ChatTurn(string Role, string Text, string[]? References = null);
public record ChatSource(string Title, string Url, string Excerpt);
internal record ChatOption(string Label, Func<ChatbotResponse> Resolve);

public class ChatbotResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> RelatedLinks { get; set; } = [];
    public List<string> Suggestions { get; set; } = [];
    public List<ChatSource> Sources { get; set; } = [];
    public string Mode { get; set; } = "local";
    internal bool AllowGeneration { get; init; }
    internal bool UsesHistory { get; init; }
    internal IReadOnlyList<ChatOption> Options { get; init; } = [];
}

public class RoboticsAssistantService(
    RoboticsChatKnowledge knowledge,
    GeminiChatClient gemini,
    IConfiguration configuration,
    ILogger<RoboticsAssistantService> logger)
{
    public Task<ChatbotResponse> ReplyAsync(string message, IReadOnlyList<ChatTurn> history,
        Func<string, Task>? onDelta, CancellationToken cancellationToken, string? pendingQuestion = null, string? language = null)
        => ReplyCoreAsync(message, history, onDelta, cancellationToken, pendingQuestion, language, localOnly: false);

    // Exercise the same rules and language selection as a visitor. A catalog
    // check may never send a question to a model or count generated text as a fix.
    internal Task<ChatbotResponse> ProbeAsync(string message, CancellationToken token)
        => ReplyCoreAsync(message, [], null, token, null, null, localOnly: true);

    private async Task<ChatbotResponse> ReplyCoreAsync(string message, IReadOnlyList<ChatTurn> history,
        Func<string, Task>? onDelta, CancellationToken cancellationToken, string? pendingQuestion, string? language,
        bool localOnly)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Match only the current question, before searching the catalog or contacting Gemini.
        var question = RoboticsChatKnowledge.Normalize(message);
        foreach (var rule in configuration.GetSection("Chatbot:FixedReplies").GetChildren())
        {
            if (rule["Reply"] is not { Length: > 0 } reply) continue;
            if (rule.GetSection("Questions").GetChildren().Any(item =>
                item.Value is { } text && RoboticsChatKnowledge.Normalize(text) == question))
                return new ChatbotResponse { Reply = reply, Mode = "fixed" };
        }

        history = knowledge.FilterHistory(history);
        if (!string.IsNullOrWhiteSpace(pendingQuestion))
            message = knowledge.ResolveChoice(message, pendingQuestion, history);
        await knowledge.PrepareEnglishAsync(message, history, language, cancellationToken);
        var answer = knowledge.Search(message, history, language);
        if (localOnly || !gemini.IsConfigured || (!answer.AllowGeneration && answer.Options.Count == 0)) return answer;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var seconds = configuration.GetValue("Chatbot:Gemini:TimeoutSeconds", 25);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(seconds, 1, answer.Options.Count > 0 ? 8 : 90)));
        var text = new StringBuilder();
        try
        {
            // Ambiguous website requests get a bounded choice, never generated
            // instructions. Permissions, public data and links stay server-side.
            if (answer.Options.Count > 0)
            {
                var selected = await gemini.ChooseAsync(message, answer.Options, timeout.Token);
                // A failed action match on this website is still a valid request
                // for help. Keep the locally generated, permission-aware choices.
                if (selected == 0 && !RoboticsChatKnowledge.MentionsThisSite(message))
                    return knowledge.Localize(RoboticsChatKnowledge.OutOfScope());
                return selected > 0 ? knowledge.Localize(answer.Options[selected - 1].Resolve()) : answer;
            }
            var context = answer.UsesHistory ? history : [];
            await foreach (var delta in gemini.StreamAsync(message, context, answer.Sources, timeout.Token, knowledge.English))
            {
                text.Append(delta);
                if (onDelta != null) await onDelta(delta);
            }

            if (text.ToString().Trim() is { Length: > 0 } reply)
            {
                if (reply is RoboticsChatKnowledge.ScopeReply or RoboticsChatKnowledge.EnglishScope) return knowledge.Localize(RoboticsChatKnowledge.OutOfScope());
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
