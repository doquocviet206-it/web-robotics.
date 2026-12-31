using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using web_robotics.Services;
using web_robotics.Models;

namespace web_robotics.Controllers
{
    public class SearchSuggestion
    {
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-search";
    }
    public sealed class SearchViewModel
    {
        public required SiteSearchQuery Query { get; init; }
        public required string Filter { get; init; }
        public required IReadOnlyList<SiteHit> Results { get; init; }
        public required Dictionary<string, int> Counts { get; init; }
        public required TimeFilter Time { get; init; }
        public string? Category { get; init; }
        public required IReadOnlyList<string> Categories { get; init; }
        public bool HasSearch { get; init; }
        public int Page { get; init; }
        public int Pages { get; init; }
        public int TotalMatches => Counts.GetValueOrDefault(Filter);
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public string? Language { get; set; }
        public string? PendingQuestion { get; set; }
        public List<ChatTurn> History { get; set; } = [];

        public bool IsValid()
        {
            if (Language is not (null or "vi" or "en") || string.IsNullOrWhiteSpace(Message) || Message.Length > 1200 || PendingQuestion?.Length > 1200 ||
                History is null || History.Count > 8 || History.Count % 2 != 0)
                return false;

            // Accept complete user/model pairs only, never a client-supplied system role.
            for (int i = 0; i < History.Count; i++)
            {
                var turn = History[i];
                if (turn is null || turn.Role != (i % 2 == 0 ? "user" : "model") ||
                    string.IsNullOrWhiteSpace(turn.Text) || turn.Text.Length > 1200)
                    return false;
                // References are ordering hints only. The assistant resolves them
                // against public entries and never requests a supplied URL.
                if (turn.References is { } refs && (turn.Role != "model" || refs.Length > 4 ||
                    refs.Any(url => string.IsNullOrEmpty(url) || url.Length > 320 || !url.StartsWith('/') ||
                        url.StartsWith("//", StringComparison.Ordinal)))) return false;
            }
            return true;
        }
    }

    public class SearchController(RoboticsAssistantService assistantService, RoboticsDataService data,
        SiteSettingsService? settings = null) : Controller
    {
        private static string Filter(SiteSearchQuery query, string? filter)
        {
            if (query.Section != null) return query.Section.Id;
            var id = filter?.ToLowerInvariant();
            return SiteSearchQuery.Sections.Any(section => section.Id == id) ? id! : "all";
        }

        public IActionResult Index(string? q, string? filter, string? category, TimeFilter time, int page = 1)
        {
            if (q?.Length > 200) return BadRequest();
            var query = new SiteSearchQuery(q);
            var scope = Filter(query, filter);
            var active = query.Original.Length > 0 || time.Active || !string.IsNullOrWhiteSpace(category)
                || !string.IsNullOrEmpty(time.Sort) || !string.IsNullOrEmpty(filter);
            var search = new SiteSearch(data, settings?.GetSettings());
            var hits = search.Find(query, category, time, categoriesOnly: !active || query.IsNoise);
            var counts = hits.GroupBy(h => h.Section.Id).ToDictionary(g => g.Key, g => g.Count());
            counts["all"] = hits.Count;
            const int pageSize = 12;
            var pages = Math.Max(1, (counts.GetValueOrDefault(scope) + pageSize - 1) / pageSize);
            page = Math.Clamp(page, 1, pages);
            return View(new SearchViewModel
            {
                Query = query, Filter = scope, Counts = counts, Time = time, HasSearch = active,
                Category = category, Categories = search.Categories.Order().ToList(),
                Page = page, Pages = pages,
                Results = hits.Where(h => scope == "all" || scope == h.Section.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize).ToList()
            });
        }

        [HttpGet]
        public IActionResult Suggest(string? q, string? filter = null, string? category = null, TimeFilter? time = null)
        {
            if (q?.Length > 200) return BadRequest();
            var query = new SiteSearchQuery(q);
            if (query.IsNoise) return Json(new List<SearchSuggestion>());
            var scope = Filter(query, filter);
            var suggestions = new List<SearchSuggestion>();
            if (!query.HasTerms && query.IssueNumber == null)
            {
                foreach (var section in SiteSearchQuery.Sections.Where(s => s.Id != "pages" &&
                    (scope == "all" || scope == s.Id)))
                    suggestions.Add(new() { Title = section.Name, Category = "Chuyên mục", Url = section.Url, Icon = section.Icon });
                if (query.Original.Length == 0 && scope == "all")
                {
                    foreach (var term in new[] { "AGV", "ROS 2", "SLAM" })
                        suggestions.Add(new() { Title = term, Category = "Từ khóa phổ biến",
                            Url = "/Search?q=" + Uri.EscapeDataString(term), Icon = "bi-search" });
                    return Json(suggestions);
                }
            }

            var hits = new SiteSearch(data, settings?.GetSettings()).Find(query, category, time ?? new(), scope);
            // Show a strong match from each relevant section before filling the remaining slots.
            var first = hits.DistinctBy(h => h.Section.Id);
            foreach (var hit in first.Concat(hits).DistinctBy(h => h.Url).Take(8 - suggestions.Count))
                suggestions.Add(new() { Title = hit.Section.Id == "magazines" ? $"{hit.Detail} · {hit.Title}" : hit.Title,
                    Category = hit.Section.Name, Url = hit.Url, Icon = hit.Section.Icon });
            return Json(suggestions);
        }

        [HttpPost]
        [EnableRateLimiting("chat")]
        [RequestSizeLimit(80 * 1024)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Chat([FromBody] ChatRequest? request,
            [FromServices] IConfiguration configuration, CancellationToken cancellationToken)
        {
            if (!configuration.GetValue<bool>("Chatbot:Enabled")) return NotFound();
            if (!ModelState.IsValid || request is null || !request.IsValid())
                return BadRequest(new { error = "Câu hỏi hoặc lịch sử trò chuyện không hợp lệ." });

            var stream = Request.GetTypedHeaders().Accept?.Any(value =>
                value.MediaType.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase) && value.Quality != 0) == true;
            if (stream)
            {
                Response.ContentType = "text/event-stream; charset=utf-8";
                Response.Headers["X-Accel-Buffering"] = "no";
                HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            }

            var result = await assistantService.ReplyAsync(request.Message.Trim(), request.History,
                stream ? text => WriteEvent(new { type = "delta", text }) : null, cancellationToken, request.PendingQuestion, request.Language);
            var response = new
            {
                type = "done",
                result.Reply, result.RelatedLinks, result.Suggestions, result.Mode,
                sources = result.Sources.Select(source => new { source.Title, source.Url })
            };
            if (!stream) return Json(response);
            await WriteEvent(response);
            return new EmptyResult();

            async Task WriteEvent(object payload)
            {
                var json = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web);
                await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
    }
}

