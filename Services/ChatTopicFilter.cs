using static web_robotics.Services.RoboticsChatKnowledge;

namespace web_robotics.Services;

public sealed class ChatTopicFilter(IConfiguration configuration)
{
    private readonly string[] _keywords = ReadPhrases(configuration, "AllowedKeywords");
    private readonly string[] _questions = ReadPhrases(configuration, "AllowedQuestions");
    private readonly string[] _followUps = ReadPhrases(configuration, "FollowUpQuestions");

    private static string[] ReadPhrases(IConfiguration configuration, string name) =>
        (configuration.GetSection($"Chatbot:{name}").Get<string[]>() ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(Normalize).Where(value => value.Length > 0).Distinct().ToArray();

    internal bool Allows(string query, bool hasContext) =>
        Has(query, _keywords) || _questions.Contains(query) || (hasContext && IsFollowUp(query));

    internal bool IsFollowUp(string query) => _followUps.Contains(query);

    // The client sends complete pairs. Only user questions can establish a topic.
    public List<ChatTurn> FilterHistory(IReadOnlyList<ChatTurn> history,
        Func<string, ChatTurn, bool>? matchesSite = null)
    {
        var accepted = new List<ChatTurn>();
        for (var i = 0; i + 1 < history.Count; i += 2)
        {
            if (history[i].Role != "user" || history[i + 1].Role != "model" ||
                (!Allows(Normalize(history[i].Text), accepted.Count > 0) &&
                 matchesSite?.Invoke(history[i].Text, history[i + 1]) != true)) continue;
            accepted.Add(history[i]);
            accepted.Add(history[i + 1]);
        }
        return accepted;
    }

    public ChatbotResponse? LocalReply(string message, bool hasContext)
    {
        var query = Normalize(message);
        if (SmallTalk(query) is { } greeting) return greeting;
        if (Allows(query, hasContext)) return null;
        return new()
        {
            Reply = "Mình chỉ hỗ trợ các chủ đề về RoboLab, robot và tự động hóa. Bạn có thể hỏi về một dự án hoặc công nghệ cụ thể, chẳng hạn “SLAM là gì?”",
            Suggestions = ["Robot AGV hoạt động thế nào?", "Blog Tuần", "Tài liệu phòng Lab"]
        };
    }
}
