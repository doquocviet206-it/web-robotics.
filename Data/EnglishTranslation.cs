namespace web_robotics.Data;

public sealed class EnglishTranslation
{
    public required string SourceHash { get; init; }
    public required string English { get; init; }
    public required string Provider { get; init; }
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
}
