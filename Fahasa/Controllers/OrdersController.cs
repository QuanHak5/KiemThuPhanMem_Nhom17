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
        private readonly FahasaContext db = new FahasaContext();

        // Lấy giỏ hàng từ Session
        private List<CartItem> GetCart()
        {
            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null)
            {
                cart = new List<CartItem>();
                Session["Cart"] = cart;
            }
            return cart;
        }

        // Lấy thông tin tài khoản hiện tại từ database
        private User GetCurrentUser()
        {
            if (!Request.IsAuthenticated || string.IsNullOrEmpty(User.Identity.Name))
            {
                return null;
            }
            return db.Users.FirstOrDefault(u => u.Username == User.Identity.Name && u.IsActive);
        }

        // Chuẩn bị dữ liệu hiển thị lại trang Checkout khi có lỗi validation
        private ActionResult PrepareCheckoutView(Order order, List<CartItem> cart)
        {
            decimal subtotal = 0;
            foreach (var item in cart)
            {
                var book = db.Books.Find(item.BookId);
                if (book != null)
                {
                    item.Price = book.Price;
                    item.Title = book.Title;
                    item.CoverImageUrl = book.CoverImageUrl;
                    subtotal += item.Price * item.Quantity;
                }
            }

            order.Subtotal = subtotal;
            order.ShippingFee = subtotal >= 300000m ? 0m : 30000m;
            order.DiscountAmount = 0m;
            order.TotalAmount = Math.Max(0m, order.Subtotal + order.ShippingFee - order.DiscountAmount);

            ViewBag.CartItems = cart;
            return View("Checkout", order);
        }

        // GET: Orders/Checkout
        [HttpGet]
        public ActionResult Checkout(int? bookId, int? quantity)
        {
            // Yêu cầu đăng nhập để liên kết đơn hàng với UserId trong database
            if (!Request.IsAuthenticated)
            {
                string returnUrl = Url.Action("Checkout", "Orders");
                if (bookId.HasValue)
                {
                    returnUrl += $"?bookId={bookId.Value}&quantity={quantity ?? 1}";
                }
                return RedirectToAction("Login", "Account", new { returnUrl });
            }

            var user = GetCurrentUser();
            if (user == null)
            {
                TempData["Error"] = "Tài khoản của bạn không tồn tại hoặc đã bị khóa.";
                return RedirectToAction("Login", "Account");
            }

            var cart = GetCart();

            // Hỗ trợ tính năng "Mua ngay": Nếu truyền bookId từ trang chi tiết sản phẩm
            if (bookId.HasValue && bookId.Value > 0)
            {
                int qty = (quantity.HasValue && quantity.Value > 0) ? quantity.Value : 1;
                var targetBook = db.Books.FirstOrDefault(b => b.BookId == bookId.Value && b.IsActive);
                if (targetBook != null && targetBook.StockQuantity > 0)
                {
                    var existing = cart.FirstOrDefault(i => i.BookId == targetBook.BookId);
                    if (existing != null)
                    {
                        existing.Quantity = Math.Min(existing.Quantity + qty, targetBook.StockQuantity);
                    }
                    else
                    {
                        cart.Add(new CartItem
                        {
                            BookId = targetBook.BookId,
                            Title = targetBook.Title,
                            Author = targetBook.Author,
                            CoverImageUrl = targetBook.CoverImageUrl,
                            Price = targetBook.Price,
                            Quantity = Math.Min(qty, targetBook.StockQuantity)
                        });
                    }
                    Session["Cart"] = cart;
                }
            }

            // Đồng bộ giá mới nhất và kiểm tra tồn kho từ database
            decimal subtotal = 0;
            var validatedCart = new List<CartItem>();
            foreach (var item in cart)
            {
                var book = db.Books.Find(item.BookId);
                if (book != null && book.IsActive)
                {
                    item.Price = book.Price;
                    item.Title = book.Title;
                    item.Author = book.Author;
                    item.CoverImageUrl = book.CoverImageUrl;
                    subtotal += item.Price * item.Quantity;
                    validatedCart.Add(item);

                    if (book.StockQuantity < item.Quantity)
                    {
                        ViewBag.StockWarning = $"Sách '{book.Title}' chỉ còn {book.StockQuantity} cuốn trong kho!";
                    }
                }
            }

            decimal shippingFee = (subtotal >= 300000m || subtotal == 0m) ? 0m : 30000m;
            decimal discountAmount = 0m;
            decimal totalAmount = Math.Max(0m, subtotal + shippingFee - discountAmount);

            var order = new Order
            {
                RecipientName = user.FullName,
                RecipientPhone = user.Phone,
                ShippingAddress = "",
                PaymentMethod = "COD",
                Subtotal = subtotal,
                ShippingFee = shippingFee,
                DiscountAmount = discountAmount,
                TotalAmount = totalAmount
            };

            ViewBag.CartItems = validatedCart;
            return View(order);
        }

        // POST: Orders/Checkout
        // Đảm bảo an toàn tuyệt đối:
        // 1. Không nhận giá tiền từ client
        // 2. Lấy giá trực tiếp từ database (db.Books) để tính lại tổng tiền
        // 3. Kiểm tra và trừ tồn kho sách theo transaction
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout([Bind(Include = "RecipientName,RecipientPhone,ShippingAddress,Note,PaymentMethod")] Order order)
        {
            if (!Request.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Orders") });
            }

            var user = GetCurrentUser();
            if (user == null)
            {
                ModelState.AddModelError("", "Tài khoản của bạn không tồn tại hoặc đã bị khóa.");
                return View(order);
            }

            var cart = GetCart();
            if (cart == null || !cart.Any())
            {
                ModelState.AddModelError("", "Giỏ hàng của bạn đang trống. Vui lòng chọn sách vào giỏ trước khi thanh toán.");
                return PrepareCheckoutView(order, new List<CartItem>());
            }

            if (!ModelState.IsValid)
            {
                return PrepareCheckoutView(order, cart);
            }

            decimal subtotal = 0;
            var orderDetailsToInsert = new List<OrderDetail>();

            // Thực thi trong Database Transaction để đảm bảo tính toàn vẹn (ACID)
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    foreach (var item in cart)
                    {
                        if (item.Quantity <= 0)
                        {
                            ModelState.AddModelError("", $"Số lượng sách '{item.Title}' phải lớn hơn 0.");
                            transaction.Rollback();
                            return PrepareCheckoutView(order, cart);
                        }

                        // 1. Truy vấn sách trực tiếp từ Database
                        var book = db.Books.Find(item.BookId);
                        if (book == null || !book.IsActive)
                        {
                            ModelState.AddModelError("", $"Sách '{item.Title}' hiện không còn kinh doanh hoặc không tồn tại.");
                            transaction.Rollback();
                            return PrepareCheckoutView(order, cart);
                        }

                        // 2. Kiểm tra tồn kho chống overselling
                        if (book.StockQuantity < item.Quantity)
                        {
                            ModelState.AddModelError("", $"Sách '{book.Title}' trong kho chỉ còn {book.StockQuantity} cuốn, không đủ cho số lượng đặt ({item.Quantity} cuốn).");
                            transaction.Rollback();
                            return PrepareCheckoutView(order, cart);
                        }

                        // 3. Lấy giá an toàn từ Database (Books)
                        decimal safePrice = book.Price;
                        subtotal += safePrice * item.Quantity;

                        // 4. Trừ tồn kho sách
                        book.StockQuantity -= item.Quantity;

                        // 5. Chuẩn bị chi tiết đơn hàng
                        var detail = new OrderDetail
                        {
                            BookId = book.BookId,
                            Quantity = item.Quantity,
                            UnitPrice = safePrice
                        };
                        orderDetailsToInsert.Add(detail);
                    }

                    // 6. Tính toán an toàn chi phí trên Server
                    // Miễn phí ship cho đơn từ 300.000đ trở lên, dưới 300.000đ áp dụng phí 30.000đ
                    decimal shippingFee = subtotal >= 300000m ? 0m : 30000m;
                    decimal discountAmount = 0m;
                    decimal totalAmount = Math.Max(0m, subtotal + shippingFee - discountAmount);

                    // Thiết lập các thuộc tính đơn hàng
                    order.UserId = user.UserId;
                    order.OrderDate = DateTime.Now;
                    order.Subtotal = subtotal;
                    order.ShippingFee = shippingFee;
                    order.DiscountAmount = discountAmount;
                    order.TotalAmount = totalAmount;

                    if (string.IsNullOrWhiteSpace(order.PaymentMethod))
                    {
                        order.PaymentMethod = "COD";
                    }

                    order.PaymentStatus = (order.PaymentMethod == "Online") ? "Paid" : "Unpaid";
                    order.OrderStatus = "Pending";

                    // 7. Lưu đơn hàng
                    db.Orders.Add(order);
                    db.SaveChanges(); // Tự động sinh OrderId

                    // 8. Lưu chi tiết đơn hàng
                    foreach (var detail in orderDetailsToInsert)
                    {
                        detail.OrderId = order.OrderId;
                        db.OrderDetails.Add(detail);
                    }
                    db.SaveChanges();

                    // Xác nhận hoàn tất transaction
                    transaction.Commit();

                    // 9. Xóa giỏ hàng sau khi đặt thành công
                    Session["Cart"] = null;

                    // Chuyển hướng tới trang thông báo thành công
                    return RedirectToAction("Success", new { id = order.OrderId });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Đã xảy ra sự cố khi đặt hàng: " + ex.Message);
                    return PrepareCheckoutView(order, cart);
                }
            }
        }

        // GET: Orders/Success/5
        [HttpGet]
        public ActionResult Success(int id)
        {
            var order = db.Orders
                .Include(o => o.OrderDetails.Select(od => od.Book))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound("Không tìm thấy thông tin đơn hàng này.");
            }

            // Bảo vệ quyền riêng tư: người dùng chỉ xem được đơn của mình (hoặc Admin)
            if (Request.IsAuthenticated)
            {
                var user = GetCurrentUser();
                if (user != null && order.UserId != user.UserId && user.Role != "Admin")
                {
                    return new HttpStatusCodeResult(403, "Bạn không có quyền truy cập thông tin đơn hàng này.");
                }
            }

            return View(order);
        }

        // GET: Orders (Lịch sử đơn hàng cá nhân)
        [Authorize]
        public ActionResult Index()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var orders = db.Orders
                .Include(o => o.OrderDetails.Select(od => od.Book))
                .Where(o => o.UserId == user.UserId)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        // GET: Orders/Details/5
        [Authorize]
        public ActionResult Details(int id)
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = db.Orders
                .Include(o => o.OrderDetails.Select(od => od.Book))
                .FirstOrDefault(o => o.OrderId == id && (o.UserId == user.UserId || user.Role == "Admin"));

            if (order == null)
            {
                return HttpNotFound("Không tìm thấy đơn hàng.");
            }

            return View(order);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
