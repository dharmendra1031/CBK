
using POS.Models;
using System;
using System.Collections.Generic;
using System.Web.Security;
namespace POS.CustomAuthentication
{
    public class CustomMembershipUser : MembershipUser
    {
        #region User Properties

        public int UserId { get; set; }
        public ICollection<AspNetRoles> Roles { get; set; }

        #endregion

        public CustomMembershipUser(AspNetUsers user) : base("CustomMembership", user.UserName, user.Id, user.Email, string.Empty, string.Empty, true, false, DateTime.Now, DateTime.Now, DateTime.Now, DateTime.Now, DateTime.Now)
        {
            UserId = int.Parse(user.Id);
            Roles = user.AspNetRoles;
        }
    }
}