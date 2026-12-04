
using Microsoft.AspNetCore.Identity;

namespace SimpleShop.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = "";
    }
}
