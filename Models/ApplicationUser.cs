
using Microsoft.AspNetCore.Identity;

namespace HERWatchesProject.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public string? ProfileImage { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
