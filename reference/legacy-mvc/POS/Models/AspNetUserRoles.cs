using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class AspNetUserRoles
    {
        public string UserId { get; set; }
        public string RoleId { get; set; }

        // Navigation properties if needed
        public virtual AspNetUser User { get; set; }
        public virtual AspNetRole Role { get; set; }
    }
    public class UserRoleViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        //public IEnumerable<SelectListItem> Roles { get; set; } // For dropdown
        public IList<string> SelectedRoles { get; set; } // User's selected roles
    }
}