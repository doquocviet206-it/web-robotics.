using Microsoft.AspNetCore.Razor.TagHelpers;

namespace web_robotics.TagHelpers;

[HtmlTargetElement("img", Attributes = "project-cover", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ProjectCoverTagHelper(IWebHostEnvironment environment) : TagHelper
{
    private const string Placeholder = "/images/robolab-favicon.png";

    public string? ProjectCover { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var source = string.IsNullOrWhiteSpace(ProjectCover) ? Placeholder : ProjectCover;
        if (source.StartsWith("~/", StringComparison.Ordinal))
            source = source[1..];

        // Local cover paths must resolve from every page, including nested detail routes.
        if (source.StartsWith("/uploads/", StringComparison.Ordinal) ||
            (!source.StartsWith('/') && !Uri.TryCreate(source, UriKind.Absolute, out _)))
        {
            var path = "/" + source.TrimStart('/');
            var file = environment.WebRootFileProvider.GetFileInfo(Uri.UnescapeDataString(path.Split('?', '#')[0]));
            source = file.Exists && !file.IsDirectory ? path : Placeholder;
        }

        if (source == Placeholder)
        {
            var classes = output.Attributes["class"]?.Value;
            output.Attributes.SetAttribute("class", $"{classes} cover-placeholder".TrimStart());
        }

        output.Attributes.SetAttribute("data-project-cover", Placeholder);
        output.Attributes.SetAttribute("src", source);
    }
}
