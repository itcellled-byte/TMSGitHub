using Microsoft.AspNetCore.Identity;

namespace TMS.Web.Models
{
    /// <summary>
    /// Extends IdentityUser. The system currently has a single role: Super Administrator.
    /// FullName is kept here for audit-log display purposes.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
