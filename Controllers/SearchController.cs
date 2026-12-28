using Microsoft.AspNetCore.Mvc;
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
    public class SearchViewModel
    {
        public string Query { get; set; } = string.Empty;
        public string Filter { get; set; } = "all";
        public List<Models.ProjectItem> Projects { get; set; } = new();
        public List<Models.KnowledgeArticle> Articles { get; set; } = new();
        public List<Models.ResearchPublication> Publications { get; set; } = new();
        public List<Models.LabDocGuide> Docs { get; set; } = new();
        public int[] GroupCounts { get; set; } = new int[4];
        public int TotalMatches => Projects.Count + Articles.Count + Publications.Count + Docs.Count;
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class SearchController : Controller
    {
        private readonly RoboticsAssistantService _assistantService;

        private readonly RoboticsDataService _data;

        public SearchController(RoboticsAssistantService assistantService, RoboticsDataService data)
        {
            _assistantService = assistantService;
            _data = data;
        }

        public IActionResult Index(string? q, string? filter, string? category, TimeFilter time)
        {
            var query = q?.Trim() ?? string.Empty;
            filter = string.IsNullOrWhiteSpace(filter) ? "all" : filter.ToLower();

            var vm = new SearchViewModel
            {
                Query = query,
                Filter = filter
            };

            var projects = _data.GetProjects();
            var articles = _data.GetKnowledgeArticles();
            var publications = _data.GetPublications();
            var docs = _data.GetLabDocs();
            var categories = ContentChoices.DomainOptions(projects.Select(p => p.Category)
                .Concat(articles.Select(a => a.Category))).Concat(publications.Select(p => p.Category))
                .Concat(docs.Select(d => d.Category));
            ViewBag.Categories = categories.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().Order().ToList();
            ViewBag.Category = category;
            ViewBag.Time = time;
            ViewBag.HasSearch = query.Length > 0 || time.Active || !string.IsNullOrWhiteSpace(category) || !string.IsNullOrEmpty(time.Sort);
            if (ViewBag.HasSearch == true)
            {
                var lower = query.ToLower();

                vm.Projects = ProjectSearch.Find(projects, query, category).ToList();

                vm.Articles = articles
                    .Where(a => a.Title.ToLower().Contains(lower) ||
                                a.Summary.ToLower().Contains(lower) ||
                                a.Tags.Any(t => t.ToLower().Contains(lower)) ||
                                a.Category.ToLower().Contains(lower))
                    .ToList();

                vm.Publications = publications
                    .Where(p => p.Title.ToLower().Contains(lower) ||
                                p.Authors.ToLower().Contains(lower) ||
                                p.Abstract.ToLower().Contains(lower) ||
                                p.JournalOrConference.ToLower().Contains(lower))
                    .ToList();

                vm.Docs = docs
                    .Where(d => d.Title.ToLower().Contains(lower) ||
                                d.Description.ToLower().Contains(lower) ||
                                d.Category.ToLower().Contains(lower))
                    .ToList();
            }

            bool InCategory(string value) => string.IsNullOrWhiteSpace(category) || string.Equals(value, category, StringComparison.OrdinalIgnoreCase);
            vm.Projects = time.Apply(vm.Projects, _ => null, p => p.Year, preserveOrder: !string.IsNullOrWhiteSpace(query));
            vm.Articles = time.Apply(vm.Articles.Where(a => ContentChoices.DomainMatches(a.Category, category)), TimeFilter.ArticleDate);
            vm.Publications = time.Apply(vm.Publications.Where(p => InCategory(p.Category)), _ => null, p => p.Year);
            vm.Docs = time.Apply(vm.Docs.Where(d => InCategory(d.Category)), _ => null);
            vm.GroupCounts = [vm.Projects.Count, vm.Articles.Count, vm.Publications.Count, vm.Docs.Count];
            if (filter != "all" && filter != "projects") vm.Projects.Clear();
            if (filter != "all" && filter != "knowledge") vm.Articles.Clear();
            if (filter != "all" && filter != "research") vm.Publications.Clear();
            if (filter != "all" && filter != "docs") vm.Docs.Clear();
            return View(vm);
        }

        [HttpGet]
        public IActionResult Suggest(string? q)
        {
            var query = q?.Trim() ?? string.Empty;
            var suggestions = new List<SearchSuggestion>();

            if (string.IsNullOrWhiteSpace(query))
            {
                suggestions.AddRange(new[]
                {
                    new SearchSuggestion { Title = "ROS 2", Category = "Từ khóa phổ biến", Url = "/Search?q=ROS+2", Icon = "bi-fire" },
                    new SearchSuggestion { Title = "SLAM", Category = "Từ khóa phổ biến", Url = "/Search?q=SLAM", Icon = "bi-fire" },
                    new SearchSuggestion { Title = "FOC BLDC", Category = "Từ khóa phổ biến", Url = "/Search?q=FOC", Icon = "bi-fire" },
                    new SearchSuggestion { Title = "Inverse Kinematics", Category = "Từ khóa phổ biến", Url = "/Search?q=Inverse+Kinematics", Icon = "bi-fire" }
                });

                foreach (var p in _data.GetProjects().Take(2))
                {
                    suggestions.Add(new SearchSuggestion
                    {
                        Title = p.Title,
                        Category = "Dự án",
                        Url = $"/Projects/Detail/{p.Slug}",
                        Icon = "bi-cpu"
                    });
                }

                foreach (var a in _data.GetKnowledgeArticles().Take(2))
                {
                    suggestions.Add(new SearchSuggestion
                    {
                        Title = a.Title,
                        Category = "Kiến thức",
                        Url = $"/Knowledge/Detail/{a.Slug}",
                        Icon = "bi-journal-code"
                    });
                }

                return Json(suggestions);
            }

            var lower = query.ToLower();

            suggestions.AddRange(ProjectSearch.Find(_data.GetProjects(), query)
                .Take(3)
                .Select(p => new SearchSuggestion
                {
                    Title = p.Title,
                    Category = "Dự án",
                    Url = $"/Projects/Detail/{p.Slug}",
                    Icon = "bi-cpu"
                }));

            suggestions.AddRange(_data.GetKnowledgeArticles()
                .Where(a => a.Title.ToLower().Contains(lower) ||
                            a.Category.ToLower().Contains(lower) ||
                            a.Tags.Any(t => t.ToLower().Contains(lower)))
                .Take(3)
                .Select(a => new SearchSuggestion
                {
                    Title = a.Title,
                    Category = "Kiến thức",
                    Url = $"/Knowledge/Detail/{a.Slug}",
                    Icon = "bi-journal-code"
                }));

            suggestions.AddRange(_data.GetPublications()
                .Where(p => p.Title.ToLower().Contains(lower) ||
                            p.JournalOrConference.ToLower().Contains(lower) ||
                            p.Category.ToLower().Contains(lower))
                .Take(2)
                .Select(p => new SearchSuggestion
                {
                    Title = p.Title,
                    Category = "Công bố",
                    Url = $"/Search?q={Uri.EscapeDataString(p.Title)}&filter=research",
                    Icon = "bi-award"
                }));

            suggestions.AddRange(_data.GetLabDocs()
                .Where(d => d.Title.ToLower().Contains(lower) ||
                            d.Category.ToLower().Contains(lower))
                .Take(2)
                .Select(d => new SearchSuggestion
                {
                    Title = d.Title,
                    Category = "Tài liệu",
                    Url = "/Docs",
                    Icon = "bi-file-earmark-text"
                }));

            return Json(suggestions
                .GroupBy(s => s.Title, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Take(8)
                .ToList());
        }

        [HttpPost]
        public IActionResult Chat([FromBody] ChatRequest? request)
        {
            var msg = request?.Message ?? string.Empty;
            var result = _assistantService.ProcessQuery(msg);
            return Json(result);
        }
    }
}

