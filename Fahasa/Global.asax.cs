using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;

namespace Fahasa
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }
        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            var identity = Context.User == null ? null : Context.User.Identity as FormsIdentity;
            if (identity == null || identity.Ticket == null) return;

            var roles = (identity.Ticket.UserData ?? "")
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            Context.User = new GenericPrincipal(identity, roles);
        }
    }
}
