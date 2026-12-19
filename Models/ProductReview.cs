
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HERWatchesProject.Models
{
    public class ProductReview
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        [Required]
        public int ProductId { get; set; }

        public Product? Product { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Please select a rating from 1 to 5 stars.")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Please write your review.")]
        [StringLength(1000, MinimumLength = 5,
            ErrorMessage = "Your review must be between 5 and 1000 characters.")]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsApproved { get; set; } = false;
    }
}
