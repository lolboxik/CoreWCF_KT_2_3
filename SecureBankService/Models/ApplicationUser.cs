using Microsoft.AspNetCore.Identity;

namespace SecureBankService.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public DateTime RegisteredDate { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    public class AppRole : IdentityRole
    {
        public string Description { get; set; } = string.Empty;
    }
}
