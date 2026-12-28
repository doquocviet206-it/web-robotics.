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
        if (source.StartsWith("/uploads/", StringComparison.Ordinal))
        {
            var path = source.Split('?', '#')[0];
            if (!environment.WebRootFileProvider.GetFileInfo(path).Exists)
                source = Placeholder;
        }

        output.Attributes.SetAttribute("data-project-cover", Placeholder);
        output.Attributes.SetAttribute("src", source);
    }
}
