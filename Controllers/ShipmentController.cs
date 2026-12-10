
using ColdChainMonitor.Data;
using ColdChainMonitor.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ShipmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ShipmentController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Shipment List
        public async Task<IActionResult> Index()
        {
            var shipments = await _context.Shipments
                .Include(s => s.Product)
                .Include(s => s.AssignedToUser)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return View(shipments);
        }

        // Shipment Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var shipment = await _context.Shipments
                .Include(s => s.Product)
                .Include(s => s.AssignedToUser)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipment == null)
                return NotFound();

            return View(shipment);
        }

        // Create Shipment - GET
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View();
        }

        // Create Shipment - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Shipment shipment)
        {
            if (await _context.Shipments.AnyAsync(
                s => s.ShipmentNumber == shipment.ShipmentNumber))
            {
                ModelState.AddModelError(
                    nameof(shipment.ShipmentNumber),
                    "Shipment number already exists.");
            }

            if (!await IsValidWorker(shipment.AssignedToUserId))
            {
                ModelState.AddModelError(
                    nameof(shipment.AssignedToUserId),
                    "Please select a valid worker.");
            }

            if (ModelState.IsValid)
            {
                shipment.Product = null;
                shipment.AssignedToUser = null;

                _context.Shipments.Add(shipment);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Shipment created and worker assigned successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdowns(
                shipment.ProductId,
                shipment.AssignedToUserId);

            return View(shipment);
        }

        // Edit Shipment - GET
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var shipment = await _context.Shipments
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipment == null)
                return NotFound();

            await LoadDropdowns(
                shipment.ProductId,
                shipment.AssignedToUserId);

            return View(shipment);
        }

        // Edit Shipment - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Shipment shipment)
        {
            if (id != shipment.Id)
                return NotFound();

            var existingShipment = await _context.Shipments
                .FirstOrDefaultAsync(s => s.Id == id);

            if (existingShipment == null)
                return NotFound();

            if (await _context.Shipments.AnyAsync(
                s => s.ShipmentNumber == shipment.ShipmentNumber
                && s.Id != shipment.Id))
            {
                ModelState.AddModelError(
                    nameof(shipment.ShipmentNumber),
                    "Shipment number already exists.");
            }

            if (!await IsValidWorker(shipment.AssignedToUserId))
            {
                ModelState.AddModelError(
                    nameof(shipment.AssignedToUserId),
                    "Please select a valid worker.");
            }

            if (ModelState.IsValid)
            {
                existingShipment.ShipmentNumber =
                    shipment.ShipmentNumber;

                existingShipment.ProductId =
                    shipment.ProductId;

                existingShipment.Origin =
                    shipment.Origin;

                existingShipment.Destination =
                    shipment.Destination;

                existingShipment.VehicleNumber =
                    shipment.VehicleNumber;

                existingShipment.StartDate =
                    shipment.StartDate;

                existingShipment.ExpectedDeliveryDate =
                    shipment.ExpectedDeliveryDate;

                existingShipment.Status =
                    shipment.Status;

                existingShipment.AssignedToUserId =
                    shipment.AssignedToUserId;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Shipment updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdowns(
                shipment.ProductId,
                shipment.AssignedToUserId);

            return View(shipment);
        }

        // Delete Shipment - GET
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var shipment = await _context.Shipments
                .Include(s => s.Product)
                .Include(s => s.AssignedToUser)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipment == null)
                return NotFound();

            return View(shipment);
        }

        // Delete Shipment - POST
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var shipment = await _context.Shipments
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipment != null)
            {
                _context.Shipments.Remove(shipment);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Shipment deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Load Product and Worker Dropdowns
        private async Task LoadDropdowns(
            int? selectedProductId = null,
            string? selectedWorkerId = null)
        {
            var products = await _context.Products
                .Where(p => p.IsActive)
                .OrderBy(p => p.ProductName)
                .ToListAsync();

            ViewBag.ProductId = new SelectList(
                products,
                "Id",
                "ProductName",
                selectedProductId);

            var workers = await _userManager
                .GetUsersInRoleAsync("User");

            var workerOptions = new List<SelectListItem>();

            foreach (var worker in workers)
            {
                var claims = await _userManager.GetClaimsAsync(worker);

                var fullName = claims
                    .FirstOrDefault(c => c.Type == "FullName")?.Value;

                workerOptions.Add(new SelectListItem
                {
                    Text = string.IsNullOrWhiteSpace(fullName)
                        ? worker.Email
                        : fullName,

                    Value = worker.Id,

                    Selected = worker.Id == selectedWorkerId
                });
            }

            ViewBag.AssignedToUserId = workerOptions;
        }

        // Validate Worker Role
        private async Task<bool> IsValidWorker(string? workerId)
        {
            if (string.IsNullOrWhiteSpace(workerId))
                return true;

            var worker = await _userManager.FindByIdAsync(workerId);

            if (worker == null)
                return false;

            return await _userManager.IsInRoleAsync(worker, "User");
        }
    }
}
