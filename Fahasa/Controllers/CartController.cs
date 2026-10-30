using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Fahasa.Models;

namespace Fahasa.Controllers
{
    public class CartController : Controller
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

        // Lấy giỏ hàng từ Session
        private List<CartItem> GetCart()
        {
            var cart = Session[CartSessionKey] as List<CartItem>;
            if (cart == null)
            {
                cart = new List<CartItem>();
                Session[CartSessionKey] = cart;
            }
            return cart;
        }

        // GET: /Cart hoặc /Cart/Index (Xem giỏ hàng)
        public ActionResult Index()
        {
            var cart = GetCart();

            if (WantsJson)
            {
                return Json(new
                {
                    success = true,
                    totalItems = cart.Sum(x => x.Quantity),
                    subTotal = cart.Sum(x => x.TotalPrice),
                    data = cart
                }, JsonRequestBehavior.AllowGet);
            }

            return View(cart);
        }

        // GET: /Cart/GetCartData (API lấy số lượng và dữ liệu giỏ cho Header)
        [HttpGet]
        public ActionResult GetCartData()
        {
            var cart = GetCart();
            return Json(new
            {
                success = true,
                totalItems = cart.Sum(x => x.Quantity),
                subTotal = cart.Sum(x => x.TotalPrice),
                items = cart
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: /Cart/AddToCart (Thêm sách vào giỏ)
        [HttpPost]
        public ActionResult AddToCart(int bookId, int quantity = 1)
        {
            if (quantity <= 0) quantity = 1;

            var book = db.Books.FirstOrDefault(b => b.BookId == bookId && b.IsActive);
            if (book == null)
            {
                return Json(new { success = false, message = "Sách không tồn tại hoặc đã ngừng bán." });
            }

            if (book.StockQuantity <= 0)
            {
                return Json(new { success = false, message = "Sách này hiện đã hết hàng." });
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            int currentQtyInCart = item != null ? item.Quantity : 0;
            if (currentQtyInCart + quantity > book.StockQuantity)
            {
                return Json(new
                {
                    success = false,
                    message = $"Số lượng sách trong kho chỉ còn {book.StockQuantity} cuốn."
                });
            }

            if (item == null)
            {
                cart.Add(new CartItem
                {
                    BookId = book.BookId,
                    Title = book.Title,
                    Price = book.Price,
                    CoverImageUrl = book.CoverImageUrl,
                    Quantity = quantity,
                    StockQuantity = book.StockQuantity
                });
            }
            else
            {
                item.Quantity += quantity;
            }

            Session[CartSessionKey] = cart;

            return Json(new
            {
                success = true,
                message = "Đã thêm sản phẩm vào giỏ hàng thành công.",
                totalItems = cart.Sum(x => x.Quantity),
                subTotal = cart.Sum(x => x.TotalPrice)
            });
        }

        // POST: /Cart/UpdateQuantity (Cập nhật số lượng của 1 mục)
        [HttpPost]
        public ActionResult UpdateQuantity(int bookId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            if (item == null)
            {
                return Json(new { success = false, message = "Sản phẩm không có trong giỏ hàng." });
            }

            var book = db.Books.FirstOrDefault(b => b.BookId == bookId);
            if (book != null && quantity > book.StockQuantity)
            {
                return Json(new
                {
                    success = false,
                    message = $"Chỉ còn tối đa {book.StockQuantity} sản phẩm trong kho.",
                    maxStock = book.StockQuantity
                });
            }

            if (quantity <= 0)
            {
                cart.Remove(item);
            }
            else
            {
                item.Quantity = quantity;
            }

            Session[CartSessionKey] = cart;

            return Json(new
            {
                success = true,
                itemTotal = item != null ? item.TotalPrice.ToString("N0") + " đ" : "0 đ",
                subTotal = cart.Sum(x => x.TotalPrice).ToString("N0") + " đ",
                totalItems = cart.Sum(x => x.Quantity)
            });
        }

        // POST: /Cart/RemoveItem (Xóa 1 mục khỏi giỏ)
        [HttpPost]
        public ActionResult RemoveItem(int bookId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            if (item != null)
            {
                cart.Remove(item);
                Session[CartSessionKey] = cart;
            }

            return Json(new
            {
                success = true,
                message = "Đã xóa sản phẩm khỏi giỏ hàng.",
                subTotal = cart.Sum(x => x.TotalPrice).ToString("N0") + " đ",
                totalItems = cart.Sum(x => x.Quantity)
            });
        }

        // POST: /Cart/ClearCart (Xóa toàn bộ giỏ)
        [HttpPost]
        public ActionResult ClearCart()
        {
            Session[CartSessionKey] = new List<CartItem>();
            return Json(new { success = true, message = "Đã làm trống giỏ hàng." });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}