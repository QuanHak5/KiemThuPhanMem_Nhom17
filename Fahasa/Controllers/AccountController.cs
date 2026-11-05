using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Security;
using Fahasa.Models;
using Fahasa.Services;

namespace Fahasa.Controllers
{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class AccountController : Controller
    {
        private readonly UserRepository users = new UserRepository();
        private bool WantsJson { get { return (Request.AcceptTypes ?? new string[0]).Any(x => x.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0); } }

        public ActionResult Index() { return RedirectToAction("Login"); }

        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            return View(new LoginModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(LoginModel model, string returnUrl)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            if (!ModelState.IsValid) return Invalid("Login", model, 400);
            try
            {
                var user = users.FindByUsername(model.Username.Trim());
                // Thực hiện phép băm ngay cả khi tài khoản không tồn tại.
                bool valid = user == null
                    ? PasswordService.Verify(model.Password, PasswordService.Hash("dummy-password"))
                    : PasswordService.Verify(model.Password, user.PasswordHash);
                if (user == null || !valid || !user.IsActive)
                {
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
                    return Invalid("Login", model, 401);
                }
                Session.Clear();
                SignInWithRole(user);
                if (WantsJson) return Json(new { success = true, user = PublicUser(user) });
                if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                if (user.Role == AppRoles.Admin) return RedirectToAction("Index", "AdminBooks");
                return RedirectToAction("Index", "Home");
            }
            catch (SqlException) { return Unavailable("Login", model); }
            catch (ConfigurationErrorsException) { return Unavailable("Login", model); }
        }

        [HttpGet]
        public ActionResult Register() { return View(new RegisterModel()); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Register(RegisterModel model)
        {
            if (model.Password != null && model.Password.Length < 8)
                ModelState.AddModelError("Password", "Mật khẩu cần từ 8 đến 128 ký tự.");
            if (!string.IsNullOrEmpty(model.Username) &&
                !System.Text.RegularExpressions.Regex.IsMatch(model.Username, @"\A[a-zA-Z0-9_]{3,50}\z"))
                ModelState.AddModelError("Username", "Tên đăng nhập gồm 3 đến 50 chữ, số hoặc dấu gạch dưới.");
            if (!ModelState.IsValid) return Invalid("Register", model, 400);
            model.FullName = model.FullName.Trim();
            model.Email = model.Email.Trim();
            model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
            try
            {
                int id = users.Create(model);

                EnsureDefaultRole(id);
                if (WantsJson)
                {
                    Response.StatusCode = 201;
                    return Json(new { success = true, userId = id, message = "Đăng ký thành công. Vui lòng đăng nhập." });
                }
                TempData["Success"] = "Đăng ký thành công. Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ModelState.AddModelError("Username", "Tên đăng nhập đã được sử dụng.");
                    return Invalid("Register", model, 409);
                }
                return Unavailable("Register", model);
            }
            catch (ConfigurationErrorsException) { return Unavailable("Register", model); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            if (WantsJson) return Json(new { success = true });
            return RedirectToAction("Login");
        }

        // Postman phải giữ cookie, lấy token mới sau đăng nhập/đăng xuất.
        [HttpGet]
        public ActionResult Csrf()
        {
            string cookieToken, formToken;
            var cookie = Request.Cookies[AntiForgeryConfig.CookieName];
            AntiForgery.GetTokens(cookie == null ? null : cookie.Value, out cookieToken, out formToken);
            if (cookieToken != null)
                Response.Cookies.Set(new System.Web.HttpCookie(AntiForgeryConfig.CookieName, cookieToken) {
                    HttpOnly = true, Secure = Request.IsSecureConnection, Path = "/"
                });
            return Json(new { token = formToken }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult Me()
        {
            if (!Request.IsAuthenticated) return JsonError(401, "Bạn chưa đăng nhập.");
            try
            {
                var user = users.FindByUsername(User.Identity.Name);
                if (user == null || !user.IsActive)
                {
                    FormsAuthentication.SignOut();
                    return JsonError(401, "Phiên đăng nhập không hợp lệ.");
                }
                return Json(new { success = true, user = PublicUser(user) }, JsonRequestBehavior.AllowGet);
            }
            catch (SqlException) { return JsonError(503, "Không thể kết nối dữ liệu. Vui lòng thử lại sau."); }
            catch (ConfigurationErrorsException) { return JsonError(503, "Không thể kết nối dữ liệu. Vui lòng thử lại sau."); }
        }

        private object PublicUser(User user)
        {
            return new { user.UserId, user.Username, user.FullName, user.Email, user.Role };
        }

        private ActionResult Invalid(string view, object model, int status)
        {
            Response.StatusCode = status;
            Response.SuppressFormsAuthenticationRedirect = true;
            Response.TrySkipIisCustomErrors = true;
            if (WantsJson)
                return Json(new { success = false, errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                    .ToDictionary(x => x.Key, x => x.Value.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Dữ liệu không hợp lệ." : e.ErrorMessage).ToArray()) });
            return View(view, model);
        }

        private ActionResult Unavailable(string view, object model)
        {
            ModelState.AddModelError("", "Không thể kết nối dữ liệu. Vui lòng thử lại sau.");
            return Invalid(view, model, 503);
        }

        private ActionResult JsonError(int status, string message)
        {
            Response.StatusCode = status;
            Response.SuppressFormsAuthenticationRedirect = true;
            Response.TrySkipIisCustomErrors = true;
            return Json(new { success = false, message }, JsonRequestBehavior.AllowGet);
        }
        private void SignInWithRole(User user)
        {
            // Tài khoản cũ có Role null thì coi như Customer
            string role = string.IsNullOrWhiteSpace(user.Role) ? AppRoles.Customer : user.Role;

            var ticket = new FormsAuthenticationTicket(
                1, user.Username, DateTime.Now, DateTime.Now.Add(FormsAuthentication.Timeout),
                false, role, FormsAuthentication.FormsCookiePath);

            Response.Cookies.Add(new System.Web.HttpCookie(
                FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
            {
                HttpOnly = true,
                Secure = FormsAuthentication.RequireSSL,
                Path = FormsAuthentication.FormsCookiePath
            });
        }

        // Gán Customer ngay sau khi đăng ký, không phụ thuộc vào code bên trong UserRepository.Create
        private void EnsureDefaultRole(int userId)
        {
            try
            {
                using (var db = new FahasaContext())
                {
                    var u = db.Users.Find(userId);
                    if (u != null && string.IsNullOrWhiteSpace(u.Role))
                    {
                        u.Role = AppRoles.Customer;
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception) { /* Login vẫn coi Role null là Customer */ }
        }
        protected override void OnException(ExceptionContext context)
        {
            if (context.Exception is HttpAntiForgeryException)
            {
                context.ExceptionHandled = true;
                context.Result = JsonError(400, "Token chống giả mạo thiếu hoặc hết hiệu lực. Hãy tải lại form hoặc lấy token mới.");
            }
            else base.OnException(context);
        }
    }
}
