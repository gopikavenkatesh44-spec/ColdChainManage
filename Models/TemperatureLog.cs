
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.Models
{
    public class TemperatureLog
    {
        public int Id { get; set; }

        [Required]
        public int ShipmentId { get; set; }

        public Shipment? Shipment { get; set; }

        [Required]
        public decimal Temperature { get; set; }

        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        [StringLength(250)]
        public string? Remarks { get; set; }
    }
}
