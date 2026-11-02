using POS.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace POS.Middleware
{
    using System.IO;
    using System.Web;
    using System.Web.Mvc;

    public class LicenseFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string path = filterContext.HttpContext.Request.Path.ToLower();

            // Exclude activation & static files
            if (path.StartsWith("/HOME/activation") || path.StartsWith("/css") || path.StartsWith("/js"))
            {
                return;
            }

            string licensePath = HttpContext.Current.Server.MapPath("~/License.lic");
            var validator = new LicenseValidator();
            string domain = HttpContext.Current.Request.Url.Host;

            // License exists
            if (File.Exists(licensePath))
            {
                bool valid = validator.Validate(licensePath, domain);

                if (!valid)
                {
                    filterContext.Result = new ContentResult
                    {
                        Content = "License Invalid"
                    };
                    return;
                }

                return;
            }

            // Trial check
            if (TrialManager.IsTrialExpired())
            {
                filterContext.Result = new ContentResult
                {
                    Content = "Trial Expired! Please activate your license."
                };
                return;
            }

            int remainingDays = TrialManager.GetRemainingDays();
            filterContext.HttpContext.Response.Headers.Add("X-Trial-Days-Left", remainingDays.ToString());
        }
    }
}