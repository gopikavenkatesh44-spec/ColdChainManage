
using ColdChainMonitor.Data;
using ColdChainMonitor.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "User")]
    public class WorkerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public WorkerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET LOGGED-IN USER ID
        private async Task<string> GetUserId()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                throw new UnauthorizedAccessException("User not found.");

            return user.Id;
        }

        // LOAD ASSIGNED SHIPMENTS
        private async Task LoadAssignedShipments(
            int? selectedShipmentId = null)
        {
            string userId = await GetUserId();

            var shipments = await _context.Shipments
                .Include(s => s.Product)
                .Where(s => s.AssignedToUserId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            // Used by My Shipments and Report Issue views
            ViewBag.Shipments = shipments;

            // Used by Temperature Entry dropdown
            ViewBag.ShipmentId = new SelectList(
                shipments,
                "Id",
                "ShipmentNumber",
                selectedShipmentId
            );
        }

        // WORKER DASHBOARD / MY SHIPMENTS
        public async Task<IActionResult> Index()
        {
            string userId = await GetUserId();

            var shipments = await _context.Shipments
                .Include(s => s.Product)
                .Include(s => s.TemperatureLogs)
                .Where(s => s.AssignedToUserId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            ViewBag.TotalShipments = shipments.Count;

            ViewBag.InTransit = shipments.Count(
                s => s.Status == "In Transit");

            ViewBag.Delivered = shipments.Count(
                s => s.Status == "Delivered");

            ViewBag.Pending = shipments.Count(
                s => s.Status != "Delivered" &&
                     s.Status != "Cancelled");

            return View(shipments);
        }

        // UPDATE SHIPMENT STATUS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status)
        {
            string userId = await GetUserId();

            var shipment = await _context.Shipments
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.AssignedToUserId == userId);

            if (shipment == null)
                return NotFound();

            var allowedStatuses = new[]
            {
                "In Transit",
                "Delivered"
            };

            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid shipment status.";
                return RedirectToAction(nameof(Index));
            }

            if (shipment.Status == "Delivered" ||
                shipment.Status == "Cancelled")
            {
                TempData["Error"] =
                    "This shipment cannot be updated.";

                return RedirectToAction(nameof(Index));
            }

            shipment.Status = status;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Shipment status updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // TEMPERATURE ENTRY - GET
        [HttpGet]
        public async Task<IActionResult> TemperatureEntry()
        {
            await LoadAssignedShipments();

            return View(new TemperatureLog
            {
                RecordedAt = DateTime.UtcNow
            });
        }

        // TEMPERATURE ENTRY - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TemperatureEntry(
            TemperatureLog model)
        {
            string userId = await GetUserId();

            var shipment = await _context.Shipments
                .Include(s => s.Product)
                .FirstOrDefaultAsync(s =>
                    s.Id == model.ShipmentId &&
                    s.AssignedToUserId == userId);

            if (shipment == null)
            {
                ModelState.AddModelError(
                    "ShipmentId",
                    "Please select one of your assigned shipments.");
            }
            else if (shipment.Product == null)
            {
                ModelState.AddModelError(
                    "ShipmentId",
                    "Product details are not available for this shipment.");
            }

            ModelState.Remove(nameof(model.Shipment));

            if (!ModelState.IsValid)
            {
                await LoadAssignedShipments(model.ShipmentId);
                return View(model);
            }

            // GET PRODUCT DETAILS
            var product = shipment!.Product!;

            model.Shipment = null;
            model.RecordedAt = DateTime.UtcNow;

            // SAVE TEMPERATURE
            _context.TemperatureLogs.Add(model);

            await _context.SaveChangesAsync();

            // CHECK PRODUCT TEMPERATURE RANGE
            if (model.Temperature < product.MinTemperature ||
                model.Temperature > product.MaxTemperature)
            {
                string message =
                    $"Temperature violation for shipment {shipment.ShipmentNumber}. " +
                    $"Recorded: {model.Temperature}, " +
                    $"Allowed: {product.MinTemperature} to {product.MaxTemperature}.";

                if (message.Length > 300)
                    message = message[..300];

                var alert = new Alert
                {
                    ShipmentId = shipment.Id,
                    TemperatureLogId = model.Id,
                    AlertType = "Temperature Violation",
                    Message = message,
                    Severity = "High",
                    CreatedAt = DateTime.UtcNow,
                    IsResolved = false
                };

                _context.Alerts.Add(alert);

                await _context.SaveChangesAsync();

                TempData["Error"] =
                    "Temperature is outside the allowed range. Admin alert created.";
            }
            else
            {
                TempData["Success"] =
                    "Temperature recorded successfully.";
            }

            return RedirectToAction(nameof(TemperatureHistory));
        }

        // TEMPERATURE HISTORY
        public async Task<IActionResult> TemperatureHistory()
        {
            string userId = await GetUserId();

            var logs = await _context.TemperatureLogs
                .Include(t => t.Shipment)
                .ThenInclude(s => s!.Product)
                .Where(t =>
                    t.Shipment != null &&
                    t.Shipment.AssignedToUserId == userId)
                .OrderByDescending(t => t.RecordedAt)
                .ToListAsync();

            return View(logs);
        }

        // REPORT ISSUE - GET
        [HttpGet]
        public async Task<IActionResult> ReportIssue()
        {
            await LoadAssignedShipments();

            return View(new IssueReport());
        }

        // REPORT ISSUE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportIssue(
            IssueReport model)
        {
            string userId = await GetUserId();

            var shipmentExists = await _context.Shipments
                .AnyAsync(s =>
                    s.Id == model.ShipmentId &&
                    s.AssignedToUserId == userId);

            if (!shipmentExists)
            {
                ModelState.AddModelError(
                    "ShipmentId",
                    "Please select one of your assigned shipments.");
            }

            ModelState.Remove(nameof(model.Shipment));
            ModelState.Remove(nameof(model.ReportedByUserId));
            ModelState.Remove(nameof(model.Status));
            ModelState.Remove(nameof(model.CreatedAt));

            if (!ModelState.IsValid)
            {
                await LoadAssignedShipments();
                return View(model);
            }

            model.ReportedByUserId = userId;
            model.Status = "Open";
            model.CreatedAt = DateTime.UtcNow;
            model.Shipment = null;

            _context.IssueReports.Add(model);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your issue has been submitted successfully.";

            return RedirectToAction(nameof(ReportIssue));
        }
    }
}
