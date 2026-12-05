using System.Text.Json;

namespace web_robotics.Models;

public class ProjectDraft
{
    private static readonly JsonSerializerOptions ContentOptions = new() { IgnoreReadOnlyProperties = true };
    public Guid Id { get; set; }
    public int? ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public int Revision { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public void SaveContent(ProjectItem project)
    {
        Title = project.Title;
        Content = JsonSerializer.Serialize(project, ContentOptions);
        UpdatedUtc = DateTime.UtcNow;
        Revision++;
    }

    public ProjectItem ReadContent() => JsonSerializer.Deserialize<ProjectItem>(Content)!;
}
