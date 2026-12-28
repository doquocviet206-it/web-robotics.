namespace web_robotics.Models;

public record SearchField(string Name, string? Value, string Placeholder,
    string Label = "Từ khóa tra cứu", string? SuggestUrl = null, string? SuggestLabel = null);
