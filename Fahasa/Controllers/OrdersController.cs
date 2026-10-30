using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Fahasa.Models;

namespace Fahasa.Controllers
{
    public class OrdersController : Controller
    {
        private FahasaContext db = new FahasaContext();
        private const string CartSessionKey = "Fahasa_Cart";

        private bool WantsJson
        {
            get
            {
                return (Request.AcceptTypes ?? new string[0])
                    .Any(x => x.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0);
            }
        }

        private List<CartItem> GetCart()
        {
            return Session[CartSessionKey] as List<CartItem> ?? new List<CartItem>();
        }

        // GET: /Orders hoặc /Orders/Index (Trang điền thông tin thanh toán)
        [HttpGet]
        public ActionResult Index()
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                if (WantsJson)
                    return Json(new { success = false, message = "Giỏ hàng rỗng, không thể tiến hành đặt hàng." }, JsonRequestBehavior.AllowGet);

                return RedirectToAction("Index", "Cart");
            }

            var model = new Order();

            // Nếu người dùng đã đăng nhập, tự điền trước thông tin tài khoản
            if (Request.IsAuthenticated)
            {
                var currentUser = db.Users.FirstOrDefault(u => u.Username == User.Identity.Name);
                if (currentUser != null)
                {
                    model.UserId = currentUser.UserId;
                    model.ReceiverName = currentUser.FullName;
                    model.PhoneNumber = currentUser.Phone;
                }
            }

            ViewBag.Cart = cart;
            ViewBag.TotalAmount = cart.Sum(x => x.TotalPrice);

            return View(model);
        }

        // POST: /Orders/Checkout (Xử lý lưu đơn hàng & trừ kho)
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Checkout(Order model)
        {
            var cart = GetCart();

            if (!cart.Any())
            {
                if (WantsJson)
                    return Json(new { success = false, message = "Giỏ hàng đang trống." });

                ModelState.AddModelError("", "Giỏ hàng của bạn đang trống.");
                return RedirectToAction("Index", "Cart");
            }

            // Gán lại UserId nếu người dùng đăng nhập
            if (Request.IsAuthenticated)
            {
                var currentUser = db.Users.FirstOrDefault(u => u.Username == User.Identity.Name);
                if (currentUser != null)
                {
                    model.UserId = currentUser.UserId;
                }
            }

            if (!ModelState.IsValid)
            {
                if (WantsJson)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .ToDictionary(x => x.Key, x => x.Value.Errors.Select(e => e.ErrorMessage).ToArray());
                    return Json(new { success = false, errors = errors });
                }

                ViewBag.Cart = cart;
                ViewBag.TotalAmount = cart.Sum(x => x.TotalPrice);
                return View("Index", model);
            }

            // Thực hiện giao dịch nguyên tử (Atomic Transaction) đảm bảo trừ kho và tạo đơn an toàn
            using (var trans = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Kiểm tra lại số lượng tồn kho thực tế của từng cuốn sách
                    foreach (var item in cart)
                    {
                        var book = db.Books.Find(item.BookId);
                        if (book == null || !book.IsActive)
                        {
                            throw new Exception($"Sách '{item.Title}' hiện không còn kinh doanh.");
                        }
                        if (book.StockQuantity < item.Quantity)
                        {
                            throw new Exception($"Sách '{item.Title}' chỉ còn {book.StockQuantity} cuốn trong kho, không đủ đáp ứng.");
                        }

                        // Trừ tồn kho
                        book.StockQuantity -= item.Quantity;
                    }

                    // 2. Thiết lập thông tin Order
                    model.OrderDate = DateTime.Now;
                    model.Status = "Pending";
                    model.TotalAmount = cart.Sum(x => x.TotalPrice);

                    db.Orders.Add(model);
                    db.SaveChanges(); // Lưu để sinh ra OrderId

                    // 3. Tạo các bản ghi OrderDetail
                    foreach (var item in cart)
                    {
                        var detail = new OrderDetail
                        {
                            OrderId = model.OrderId,
                            BookId = item.BookId,
                            Quantity = item.Quantity,
                            UnitPrice = item.Price
                        };
                        db.OrderDetails.Add(detail);
                    }
                    db.SaveChanges();

                    trans.Commit();

                    // 4. Xóa sạch giỏ hàng sau khi đặt thành công
                    Session[CartSessionKey] = new List<CartItem>();

                    // 5. Phản hồi kết quả
                    if (WantsJson)
                    {
                        return Json(new
                        {
                            success = true,
                            message = "Đặt hàng thành công!",
                            orderId = model.OrderId,
                            totalAmount = model.TotalAmount,
                            orderDate = model.OrderDate.ToString("yyyy-MM-dd HH:mm:ss")
                        });
                    }

                    return RedirectToAction("Confirmation", new { id = model.OrderId });
                }
                catch (Exception ex)
                {
                    trans.Rollback();

                    if (WantsJson)
                        return Json(new { success = false, message = ex.Message });

                    ModelState.AddModelError("", ex.Message);
                    ViewBag.Cart = cart;
                    ViewBag.TotalAmount = cart.Sum(x => x.TotalPrice);
                    return View("Index", model);
                }
            }
        }

        // GET: /Orders/Confirmation/5 (Trang thông báo đặt hàng thành công)
        [HttpGet]
        public ActionResult Confirmation(int id)
        {
            var order = db.Orders.Include(o => o.OrderDetails.Select(d => d.Book))
                                 .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            if (WantsJson)
            {
                return Json(new
                {
                    success = true,
                    order = new
                    {
                        order.OrderId,
                        order.ReceiverName,
                        order.PhoneNumber,
                        order.ShippingAddress,
                        order.TotalAmount,
                        order.Status,
                        order.OrderDate,
                        items = order.OrderDetails.Select(d => new
                        {
                            d.BookId,
                            d.Book.Title,
                            d.UnitPrice,
                            d.Quantity,
                            d.TotalPrice
                        })
                    }
                }, JsonRequestBehavior.AllowGet);
            }

            return View(order);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}