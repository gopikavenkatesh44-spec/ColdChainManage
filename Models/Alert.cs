
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.Models
{
    public class Alert
    {
        public int Id { get; set; }

        [Required]
        public int ShipmentId { get; set; }

        public Shipment? Shipment { get; set; }

        public int? TemperatureLogId { get; set; }

        public TemperatureLog? TemperatureLog { get; set; }

        [Required]
        [StringLength(50)]
        public string AlertType { get; set; } = "Temperature Violation";

        [Required]
        [StringLength(300)]
        public string Message { get; set; } = string.Empty;

        public string Severity { get; set; } = "High";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsResolved { get; set; } = false;
    }
}
