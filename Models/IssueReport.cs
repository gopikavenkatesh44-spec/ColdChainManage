
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.Models
{
    public class IssueReport
    {
        public int Id { get; set; }

        [Required]
        public int ShipmentId { get; set; }

        public Shipment? Shipment { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Severity { get; set; } = "Medium";

        [StringLength(30)]
        public string Status { get; set; } = "Open";

        public string? ReportedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
