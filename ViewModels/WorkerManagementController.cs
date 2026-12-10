
using ColdChainMonitor.Data;
using ColdChainMonitor.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class WorkerManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public WorkerManagementController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // WORKER MANAGEMENT INDEX
        public async Task<IActionResult> Index()
        {
            var workers = await _userManager.GetUsersInRoleAsync("User");

            var workerIds = workers.Select(w => w.Id).ToList();

            var assignedCounts = await _context.Shipments
                .Where(s => s.AssignedToUserId != null &&
                            workerIds.Contains(s.AssignedToUserId))
                .GroupBy(s => s.AssignedToUserId)
                .Select(g => new
                {
                    WorkerId = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            ViewBag.AssignedCounts = assignedCounts.ToDictionary(
                x => x.WorkerId!,
                x => x.Count);

            // Get worker full names
            var workerNames = new Dictionary<string, string>();

            foreach (var worker in workers)
            {
                var claims = await _userManager.GetClaimsAsync(worker);

                var fullName = claims
                    .FirstOrDefault(c => c.Type == "FullName")
                    ?.Value;

                workerNames[worker.Id] =
                    !string.IsNullOrWhiteSpace(fullName)
                        ? fullName
                        : "Name not added";
            }

            ViewBag.WorkerNames = workerNames;

            ViewBag.TotalWorkers = workers.Count;

            ViewBag.TotalShipments =
                await _context.Shipments.CountAsync();

            return View(workers);
        }

        // ASSIGN SHIPMENT - GET
        [HttpGet]
        public async Task<IActionResult> Assign()
        {
            await LoadAssignmentOptions();

            return View(new WorkerAssignmentViewModel());
        }

        // ASSIGN SHIPMENT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
            WorkerAssignmentViewModel model)
        {
            var worker = await _userManager.FindByIdAsync(model.WorkerId);

            if (worker == null ||
                !await _userManager.IsInRoleAsync(worker, "User"))
            {
                ModelState.AddModelError(
                    nameof(model.WorkerId),
                    "Please select a valid worker.");
            }

            var shipment = await _context.Shipments
                .FirstOrDefaultAsync(s => s.Id == model.ShipmentId);

            if (shipment == null)
            {
                ModelState.AddModelError(
                    nameof(model.ShipmentId),
                    "Please select a valid shipment.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAssignmentOptions();
                return View(model);
            }

            shipment!.AssignedToUserId = worker!.Id;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Shipment {shipment.ShipmentNumber} assigned successfully.";

            return RedirectToAction(nameof(Index));
        }

        // VIEW ASSIGNED SHIPMENTS
        public async Task<IActionResult> AssignedShipments(string workerId)
        {
            var worker = await _userManager.FindByIdAsync(workerId);

            if (worker == null ||
                !await _userManager.IsInRoleAsync(worker, "User"))
            {
                return NotFound();
            }

            var shipments = await _context.Shipments
                .Include(s => s.Product)
                .Where(s => s.AssignedToUserId == workerId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            ViewBag.WorkerName = await GetWorkerNameAsync(worker);

            return View(shipments);
        }

        // LOAD DROPDOWN OPTIONS
        private async Task LoadAssignmentOptions()
        {
            var workers = await _userManager.GetUsersInRoleAsync("User");

            var workerOptions = new List<SelectListItem>();

            foreach (var worker in workers)
            {
                var fullName = await GetWorkerNameAsync(worker);

                workerOptions.Add(new SelectListItem
                {
                    Value = worker.Id,
                    Text = fullName
                });
            }

            var shipments = await _context.Shipments
                .Where(s => s.Status != "Delivered" &&
                            s.Status != "Cancelled")
                .OrderBy(s => s.ShipmentNumber)
                .ToListAsync();

            ViewBag.Workers = new SelectList(
                workerOptions,
                "Value",
                "Text");

            ViewBag.Shipments = new SelectList(
                shipments,
                "Id",
                "ShipmentNumber");
        }

        // GET WORKER FULL NAME
        private async Task<string> GetWorkerNameAsync(
            IdentityUser worker)
        {
            var claims = await _userManager.GetClaimsAsync(worker);

            var fullName = claims
                .FirstOrDefault(c => c.Type == "FullName")
                ?.Value;

            return !string.IsNullOrWhiteSpace(fullName)
                ? fullName
                : "Name not added";
        }
    }
}
