using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Fahasa.Models;

namespace Fahasa.Controllers
{
    public class CartController : Controller
    {
        private readonly FahasaContext db = new FahasaContext();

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

        // GET: Cart
        public ActionResult Index()
        {
            var cart = GetCart();

            // Cập nhật giá và thông tin mới nhất từ database
            decimal subtotal = 0;
            foreach (var item in cart)
            {
                var book = db.Books.Find(item.BookId);
                if (book != null)
                {
                    item.Price = book.Price;
                    item.Title = book.Title;
                    item.Author = book.Author;
                    item.CoverImageUrl = book.CoverImageUrl;
                    subtotal += item.Price * item.Quantity;
                }
            }

            decimal shippingFee = (subtotal >= 300000m || subtotal == 0m) ? 0m : 30000m;
            decimal totalAmount = subtotal + shippingFee;

            ViewBag.Subtotal = subtotal;
            ViewBag.ShippingFee = shippingFee;
            ViewBag.TotalAmount = totalAmount;

            return View(cart);
        }

        // POST/GET: Cart/AddToCart
        public ActionResult AddToCart(int bookId, int quantity = 1)
        {
            var book = db.Books.FirstOrDefault(b => b.BookId == bookId && b.IsActive);
            if (book == null)
            {
                TempData["Error"] = "Sách không tồn tại hoặc đã ngừng kinh doanh.";
                return RedirectToAction("Index", "Books");
            }

            if (book.StockQuantity <= 0)
            {
                TempData["Error"] = $"Sách '{book.Title}' hiện đã hết hàng.";
                return RedirectToAction("Index", "Books");
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(i => i.BookId == bookId);

            if (item != null)
            {
                int newQty = item.Quantity + quantity;
                if (newQty > book.StockQuantity)
                {
                    TempData["Warning"] = $"Số lượng yêu cầu vượt quá tồn kho. Đã điều chỉnh về tối đa {book.StockQuantity} cuốn.";
                    item.Quantity = book.StockQuantity;
                }
                else if (newQty > 50)
                {
                    TempData["Warning"] = "Fahasa quy định giới hạn mua tối đa 50 cuốn/sách.";
                    item.Quantity = 50;
                }
                else
                {
                    item.Quantity = newQty;
                }
            }
            else
            {
                int initialQty = Math.Min(quantity, book.StockQuantity);
                if (initialQty > 50) initialQty = 50;

                cart.Add(new CartItem
                {
                    BookId = book.BookId,
                    Title = book.Title,
                    Author = book.Author,
                    CoverImageUrl = book.CoverImageUrl,
                    Price = book.Price,
                    Quantity = initialQty
                });
            }

            Session["Cart"] = cart;
            TempData["Success"] = $"Đã thêm '{book.Title}' vào giỏ hàng.";
            return RedirectToAction("Index");
        }

        // POST: Cart/UpdateQuantity
        [HttpPost]
        public ActionResult UpdateQuantity(int bookId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(i => i.BookId == bookId);
            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    var book = db.Books.Find(bookId);
                    if (book != null && quantity > book.StockQuantity)
                    {
                        item.Quantity = book.StockQuantity;
                        TempData["Warning"] = $"Tồn kho chỉ còn {book.StockQuantity} cuốn.";
                    }
                    else if (quantity > 50)
                    {
                        item.Quantity = 50;
                        TempData["Warning"] = "Giới hạn mua tối đa 50 cuốn mỗi đầu sách.";
                    }
                    else
                    {
                        item.Quantity = quantity;
                    }
                }
                Session["Cart"] = cart;
            }
            return RedirectToAction("Index");
        }

        // GET: Cart/Remove
        public ActionResult Remove(int bookId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(i => i.BookId == bookId);
            if (item != null)
            {
                cart.Remove(item);
                Session["Cart"] = cart;
                TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            }
            return RedirectToAction("Index");
        }

        // GET: Cart/Clear
        public ActionResult Clear()
        {
            Session["Cart"] = null;
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
