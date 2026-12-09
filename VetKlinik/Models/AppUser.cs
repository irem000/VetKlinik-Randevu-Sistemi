using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models
{
    public class AppUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? McpApiToken { get; set; }
    }
}