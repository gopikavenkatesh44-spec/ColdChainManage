
using ColdChainMonitor.Data;
using ColdChainMonitor.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TemperatureLogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TemperatureLogController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Temperature Monitoring List
        public async Task<IActionResult> Index()
        {
            var temperatureLogs = await _context.TemperatureLogs
                .Include(t => t.Shipment)
                .ThenInclude(s => s!.Product)
                .OrderByDescending(t => t.RecordedAt)
                .ToListAsync();

            return View(temperatureLogs);
        }

        // Add Temperature Page
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadShipments();

            var model = new TemperatureLog
            {
                RecordedAt = DateTime.UtcNow
            };

            return View(model);
        }

        // Save Temperature
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TemperatureLog model)
        {
            if (!ModelState.IsValid)
            {
                await LoadShipments();
                return View(model);
            }

            var shipment = await _context.Shipments
                .Include(s => s.Product)
                .FirstOrDefaultAsync(s => s.Id == model.ShipmentId);

            if (shipment == null || shipment.Product == null)
            {
                ModelState.AddModelError(
                    "ShipmentId",
                    "Please select a valid shipment.");

                await LoadShipments();
                return View(model);
            }

            // Save temperature record
            model.Shipment = null;

            _context.TemperatureLogs.Add(model);

            await _context.SaveChangesAsync();

            // Check product temperature limits
            var product = shipment.Product;

            bool temperatureExceeded =
                model.Temperature < product.MinTemperature ||
                model.Temperature > product.MaxTemperature;

            // Automatically create alert
            if (temperatureExceeded)
            {
                var alert = new Alert
                {
                    ShipmentId = shipment.Id,
                    TemperatureLogId = model.Id,
                    AlertType = "Temperature Violation",
                    Message =
                        $"Temperature {model.Temperature}°C is outside " +
                        $"the allowed range ({product.MinTemperature}°C " +
                        $"to {product.MaxTemperature}°C) for shipment " +
                        $"{shipment.ShipmentNumber}.",
                    Severity = "High",
                    CreatedAt = DateTime.UtcNow,
                    IsResolved = false
                };

                _context.Alerts.Add(alert);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Temperature saved successfully! Alert generated.";
            }
            else
            {
                TempData["Success"] =
                    "Temperature recorded successfully. Temperature is within the allowed range.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Load Shipment Dropdown
        private async Task LoadShipments()
        {
            var shipments = await _context.Shipments
                .OrderBy(s => s.ShipmentNumber)
                .ToListAsync();

            ViewBag.ShipmentId = new SelectList(
                shipments,
                "Id",
                "ShipmentNumber");
        }
    }
}
