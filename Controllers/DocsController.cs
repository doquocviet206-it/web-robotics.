using Microsoft.AspNetCore.Mvc;
using System.Linq;
using web_robotics.Services;

namespace web_robotics.Controllers
{
    public class DocsController : Controller
    {
        private readonly RoboticsDataService _data;
        public DocsController(RoboticsDataService data) => _data = data;

        public IActionResult Index(string? category)
        {
            var catalog = _data.GetLabDocs();
            var docs = catalog.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                docs = docs.Where(d => d.Category.Contains(category, System.StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.CurrentCategory = category ?? "All";
            ViewBag.Categories = catalog.Select(d => d.Category).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct().ToList();
            ViewBag.HasPolicies = catalog.Any(d => d.Category.Contains("SOP", System.StringComparison.OrdinalIgnoreCase) ||
                d.Category.Contains("Chính sách", System.StringComparison.OrdinalIgnoreCase));
            return View(docs.ToList());
        }
    }
}


