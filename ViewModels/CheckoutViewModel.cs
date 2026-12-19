
using System.ComponentModel.DataAnnotations;

namespace HERWatchesProject.ViewModels
{
    public class CheckoutViewModel
    {
        public int? SelectedAddressId { get; set; }

        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(150)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone number.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(20)]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your shipping address.")]
        [StringLength(250)]
        [Display(Name = "Complete Address")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your city.")]
        [StringLength(100)]
        [Display(Name = "City")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your postal code.")]
        [StringLength(20)]
        [Display(Name = "Postal Code")]
        public string PostalCode { get; set; } = string.Empty;
    }
}
