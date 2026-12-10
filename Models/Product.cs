
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        [Required]
        public decimal MinTemperature { get; set; }

        [Required]
        public decimal MaxTemperature { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Shipment> Shipments { get; set; }
            = new List<Shipment>();
    }
}
