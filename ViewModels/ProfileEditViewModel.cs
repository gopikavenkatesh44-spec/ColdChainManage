
using System.ComponentModel.DataAnnotations;

namespace ColdChainMonitor.ViewModels
{
    public class ProfileEditViewModel
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile number is required")]
        [Phone(ErrorMessage = "Enter a valid mobile number")]
        [StringLength(20)]
        [Display(Name = "Mobile Number")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
