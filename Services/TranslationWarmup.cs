using System.Net;
using System.Threading.Channels;
using web_robotics.Models;

namespace web_robotics.Services;

// Save immutable snapshots of public fields after publication. No DbContext,
// editor data or HTTP request survives in the background queue.
public sealed class TranslationWarmup(TranslationService translations, ILogger<TranslationWarmup> logger)
    : BackgroundService
{
    private sealed record Content(string?[] Fields, string? Markdown = null, string? Title = null,
        string[]? Features = null, bool IncludeImageContent = false);
    private readonly Channel<Content> _work = Channel.CreateBounded<Content>(
        new BoundedChannelOptions(128) { SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest });

    public void Published(object entity)
    {
        Content? content = entity switch
        {
            KnowledgeArticle { ReviewStatus: ArticleReviewStatus.Published } a =>
                new([a.Summary, CustomDomain(a.Category), .. a.Tags.Select(tag => "#" + tag)], a.ContentMarkdown, a.Title),
            ProjectItem { IsHidden: false, DeletedUtc: null, IsScheduled: false } p =>
                new([p.ShortDescription, CustomDomain(p.Category), p.Specifications, p.ImageCaption,
                    LabProjectContent.VisibleImageContent(p), p.TechStack],
                    LabProjectContent.VisibleDescription(p), p.Title, [.. p.KeyFeatures], IncludeImageContent: true),
            MagazineIssue { IsPublished: true } issue => new([issue.Name, issue.Topic, issue.Introduction]),
            LabDocGuide doc => new([doc.Title, doc.Description, doc.Category, doc.TargetAudience]),
            ResearchPublication paper => new([paper.Title, paper.Abstract, paper.Category]),
            _ => null
        };
        if (content != null && translations.Available) _work.Writer.TryWrite(content);
    }

    private static string? CustomDomain(string? category)
    {
        var name = ContentChoices.Domain(category);
        return ContentChoices.Domains.Contains(name) ? null : name;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var content in _work.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                var fields = content.Fields.Select(WebUtility.HtmlEncode);
                var html = string.Join("<br>", fields) + "<br>" +
                    MarkdownContentHelper.RenderWithImages(content.Markdown, content.IncludeImageContent);
                var titles = TranslationService.Segments(WebUtility.HtmlEncode(content.Title) ?? "")
                    .Select(text => new TranslationSegment(text, TranslationKind.Title));
                var features = TranslationService.Segments(string.Join("<br>", (content.Features ?? []).Select(WebUtility.HtmlEncode)))
                    .Select(text => new TranslationSegment(text, TranslationKind.Feature));
                var body = TranslationService.Segments(html).Select(text => new TranslationSegment(text, TranslationKind.Text));
                await translations.PrepareAsync(titles.Concat(features).Concat(body), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not prepare English translation ({Reason}).", ex.GetType().Name);
            }
        }
    }
}
