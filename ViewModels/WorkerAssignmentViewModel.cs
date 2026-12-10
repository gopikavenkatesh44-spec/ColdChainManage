
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.ViewModels
{
    public class WorkerAssignmentViewModel
    {
        [Required]
        public int ShipmentId { get; set; }

        [Required]
        public string WorkerId { get; set; } = string.Empty;

        public string? ShipmentNumber { get; set; }

        public string? WorkerName { get; set; }
    }
}
