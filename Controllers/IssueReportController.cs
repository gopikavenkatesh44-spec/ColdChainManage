
using ColdChainMonitor.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class IssueReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public IssueReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var reports = await _context.IssueReports
                .Include(r => r.Shipment)
                .ThenInclude(s => s!.Product)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.TotalReports = reports.Count;
            ViewBag.OpenReports = reports.Count(r => r.Status == "Open");
            ViewBag.ResolvedReports = reports.Count(r => r.Status == "Resolved");

            return View(reports);
        }

        public async Task<IActionResult> Details(int id)
        {
            var report = await _context.IssueReports
                .Include(r => r.Shipment)
                .ThenInclude(s => s!.Product)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            return View(report);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var allowedStatuses = new[] { "Open", "In Progress", "Resolved" };

            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid issue status.";
                return RedirectToAction(nameof(Index));
            }

            var report = await _context.IssueReports
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            report.Status = status;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Issue status updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
