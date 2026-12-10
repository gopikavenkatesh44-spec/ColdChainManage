
using ColdChainMonitor.Data;
using ColdChainMonitor.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ColdChainMonitor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AlertController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AlertController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all alerts
        public async Task<IActionResult> Index()
        {
            var alerts = await _context.Alerts
                .Include(a => a.Shipment)
                .Include(a => a.TemperatureLog)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(alerts);
        }

        // Display alert details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var alert = await _context.Alerts
                .Include(a => a.Shipment)
                .Include(a => a.TemperatureLog)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (alert == null)
                return NotFound();

            return View(alert);
        }

        // Mark alert as resolved
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(int id)
        {
            var alert = await _context.Alerts.FindAsync(id);

            if (alert == null)
                return NotFound();

            alert.IsResolved = true;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Mark alert as unresolved
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reopen(int id)
        {
            var alert = await _context.Alerts.FindAsync(id);

            if (alert == null)
                return NotFound();

            alert.IsResolved = false;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
