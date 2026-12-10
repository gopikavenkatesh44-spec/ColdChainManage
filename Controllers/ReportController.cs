
using ColdChainMonitor.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Product Summary
            ViewBag.TotalProducts =
                await _context.Products.CountAsync();

            ViewBag.ActiveProducts =
                await _context.Products.CountAsync(p => p.IsActive);

            // Shipment Summary
            var shipments = await _context.Shipments.ToListAsync();

            ViewBag.TotalShipments = shipments.Count;

            ViewBag.DeliveredShipments =
                shipments.Count(s => s.Status == "Delivered");

            ViewBag.InTransitShipments =
                shipments.Count(s => s.Status == "In Transit");

            // Dynamic shipment status chart
            ViewBag.ShipmentStatuses = shipments
                .GroupBy(s => s.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToList();

            // Temperature Summary
            var temperatureLogs = await _context.TemperatureLogs
                .Include(t => t.Shipment)
                .ThenInclude(s => s!.Product)
                .OrderByDescending(t => t.RecordedAt)
                .ToListAsync();

            ViewBag.TotalReadings = temperatureLogs.Count;

            ViewBag.OutOfRangeReadings = temperatureLogs.Count(t =>
                t.Shipment?.Product != null &&
                (t.Temperature < t.Shipment.Product.MinTemperature ||
                 t.Temperature > t.Shipment.Product.MaxTemperature));

            // Last 7 days temperature readings
            var lastSevenDays = Enumerable.Range(0, 7)
                .Select(i => DateTime.UtcNow.Date.AddDays(-6 + i))
                .ToList();

            ViewBag.TemperatureTrend = lastSevenDays.Select(date => new
            {
                Date = date.ToString("dd MMM"),
                Average = temperatureLogs
                    .Where(t => t.RecordedAt.Date == date)
                    .Select(t => (double?)t.Temperature)
                    .Average() ?? 0
            }).ToList();

            // Alert Summary
            ViewBag.TotalAlerts =
                await _context.Alerts.CountAsync();

            ViewBag.PendingAlerts =
                await _context.Alerts.CountAsync(a => !a.IsResolved);

            ViewBag.ResolvedAlerts =
                await _context.Alerts.CountAsync(a => a.IsResolved);

            // Product Temperature Details
            ViewBag.Products = await _context.Products
                .Select(p => new
                {
                    p.ProductName,
                    p.MinTemperature,
                    p.MaxTemperature,
                    p.IsActive
                })
                .ToListAsync();

            // Recent Shipments
            ViewBag.RecentShipments = await _context.Shipments
                .Include(s => s.Product)
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }
    }
}
