using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using web_robotics.Services;

namespace web_robotics.TagHelpers;

[HtmlTargetElement(Attributes = "mt-public")]
public sealed class PublicTranslationTagHelper(TranslationService translations) : TagHelper
{
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.Attributes.RemoveAll("mt-public");
        if (ViewContext.ViewData.Model is Models.MagazineReading { IsPreview: true } ||
            ViewContext.RouteData.Values["controller"]?.ToString() is not
            ("Home" or "Projects" or "Knowledge" or "Research" or "Docs" or "Magazines" or "Search")) return;
        var content = await output.GetChildContentAsync();
        var kind = context.AllAttributes["mt-public"]?.Value?.ToString() switch
        {
            "title" => TranslationKind.Title,
            "feature" => TranslationKind.Feature,
            _ => TranslationKind.Text
        };
        var ready = await translations.ReadyAsync(content.GetContent(), ViewContext.HttpContext.RequestAborted, kind);
        if (ready.Count > 0)
            output.Attributes.SetAttribute("data-mt-cache", System.Text.Json.JsonSerializer.Serialize(ready));
        if (translations.Available || ready.Count > 0)
            output.Attributes.SetAttribute("data-mt", translations.Available ? "" : "cached");
    }
}
