
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        public IActionResult Index()
        {
            ViewBag.SystemName = "Cold Chain Monitor";
            ViewBag.ApplicationVersion = "1.0.0";
            ViewBag.Environment = "Development";
            ViewBag.AdminEmail = User.Identity?.Name;

            return View();
        }
    }
}
