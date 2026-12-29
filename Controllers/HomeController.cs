using Microsoft.AspNetCore.Mvc;
using web_robotics.Services;
using web_robotics.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace web_robotics.Controllers
{
    public class HomeController : Controller
    {
        private readonly RoboticsDataService _data;
        public HomeController(RoboticsDataService data) => _data = data;

        public IActionResult Index()
        {
            var overview = _data.GetLabOverview();
            return View(overview);
        }

        public IActionResult About()
        {
            return RedirectToAction(nameof(Index), null, null, "about-lab");
        }

        [HttpGet]
        public IActionResult Contact() => View(new LabContactForm());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("lab-contact")]
        [RequestSizeLimit(24 * 1024)]
        public async Task<IActionResult> Contact(LabContactForm input, [FromServices] AccountMail mail, CancellationToken ct)
        {
            if (!mail.ContactConfigured)
            {
                ModelState.AddModelError("", "Biểu mẫu liên hệ hiện chưa khả dụng.");
                return View(input);
            }

            var email = AccountMail.ValidEmail(input.Email);
            if (email == null) ModelState.AddModelError(nameof(input.Email), "Email chưa hợp lệ.");
            if (!ModelState.IsValid) return View(input);

            if (!await mail.SendContactAsync(input.Name.Trim(), email!, input.Message.Trim(), ct))
            {
                ModelState.AddModelError("", "Chưa gửi được lời nhắn. Hãy thử lại hoặc liên hệ trực tiếp qua email.");
                return View(input);
            }

            TempData["ContactSent"] = true;
            return RedirectToAction(nameof(Contact));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}


