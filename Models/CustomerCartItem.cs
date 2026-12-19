
using System.ComponentModel.DataAnnotations;

namespace HERWatchesProject.Models
{
    public class CustomerCartItem
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int ProductId { get; set; }

        public int Quantity { get; set; }
    }
}
