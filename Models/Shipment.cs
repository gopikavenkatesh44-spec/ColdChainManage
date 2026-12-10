
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ColdChainMonitor.Models
{
    public class Shipment
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ShipmentNumber { get; set; } = string.Empty;

        [Required]
        public int ProductId { get; set; }

        public Product? Product { get; set; }

        [Required]
        [StringLength(150)]
        public string Origin { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Destination { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string VehicleNumber { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime? ExpectedDeliveryDate { get; set; }

        public string Status { get; set; } = "In Transit";

        // Worker Assignment
        public string? AssignedToUserId { get; set; }

        public IdentityUser? AssignedToUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<TemperatureLog> TemperatureLogs { get; set; }
            = new List<TemperatureLog>();

        public ICollection<Alert> Alerts { get; set; }
            = new List<Alert>();
    }
}
