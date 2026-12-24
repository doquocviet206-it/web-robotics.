namespace web_robotics.Services;

public sealed record LabProjectFigure(string Url, string Caption, string Source);

public sealed record LabProjectTable(string Caption, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record LabProjectSection(
    string Id,
    string Title,
    IReadOnlyList<string> Paragraphs,
    IReadOnlyList<LabProjectFigure> Figures,
    LabProjectTable? Table = null);

public static partial class LabProjectDetails
{
    public static IReadOnlyList<LabProjectSection> GetSections(string slug) => slug switch
    {
        "lab-robot-agv" => Agv,
        "lab-platform-oia" => Oia,
        "lab-tai-tao-3d-vr" => Vr,
        "lab-filmbot" => Filmbot,
        _ => []
    };

    public static string? GetBlogTag(string slug) => slug switch
    {
        "lab-robot-agv" => "Robot AGV",
        "lab-platform-oia" => "Platform OIA",
        "lab-filmbot" => "Xe quay phim tự hành",
        _ => null
    };
}
