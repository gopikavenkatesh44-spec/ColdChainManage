
using ColdChainMonitor.Data;
using ColdChainMonitor.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace ColdChainMonitor.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult PublicHome()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            ViewBag.TotalProducts = await _context.Products.CountAsync();
            ViewBag.ActiveProducts = await _context.Products.CountAsync(p => p.IsActive);
            ViewBag.TotalShipments = await _context.Shipments.CountAsync();
            ViewBag.TemperatureAlerts = await _context.Alerts.CountAsync();

            return View();
        }

        [Authorize(Roles = "User")]
        public async Task<IActionResult> UserDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var shipments = _context.Shipments
                .Where(s => s.AssignedToUserId == userId);

            ViewBag.FullName = User.FindFirst("FullName")?.Value
                               ?? User.Identity?.Name
                               ?? "Worker";

            ViewBag.ActiveProducts =
                await _context.Products.CountAsync(p => p.IsActive);

            ViewBag.TotalAssignedShipments =
                await shipments.CountAsync();

            ViewBag.InTransitShipments =
                await shipments.CountAsync(s => s.Status == "In Transit");

            ViewBag.DeliveredShipments =
                await shipments.CountAsync(s => s.Status == "Delivered");

            ViewBag.PendingShipments =
                await shipments.CountAsync(s => s.Status == "Pending");

            ViewBag.TotalTemperatureReadings =
                await _context.TemperatureLogs
                    .CountAsync(t => t.Shipment != null &&
                                     t.Shipment.AssignedToUserId == userId);

            ViewBag.RecentShipments =
                await shipments
                    .Include(s => s.Product)
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(5)
                    .ToListAsync();

            return View();
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
