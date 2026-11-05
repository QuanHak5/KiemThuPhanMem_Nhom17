using System.Web.Mvc;
using Fahasa.Models;

namespace Fahasa.Filters
{
    public class AdminAuthorizeAttribute : AuthorizeAttribute
    {
        public AdminAuthorizeAttribute() { Roles = AppRoles.Admin; }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Request.IsAuthenticated)
                filterContext.Result = new HttpStatusCodeResult(403, "Bạn không có quyền truy cập chức năng này.");
            else
                base.HandleUnauthorizedRequest(filterContext);
        }
    }
}