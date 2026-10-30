using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Fahasa.Models;
using PagedList;

namespace Fahasa.Controllers
{
    public class BooksController : Controller
    {
        private FahasaContext db = new FahasaContext();

        // Kiểm tra xem Client (Postman/AJAX/App) có yêu cầu JSON hay không
        private bool WantsJson
        {
            get
            {
                return (Request.AcceptTypes ?? new string[0])
                    .Any(x => x.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0);
            }
        }

        // GET: /Books hoặc /Books/Index
        public ActionResult Index(string searchString, int? categoryId, int? page, int pageSize = 10)
        {
            var query = db.Books.Include("Category")
                                .Where(b => b.IsActive)
                                .AsQueryable();

            // 1. Tìm kiếm theo tiêu đề hoặc tác giả
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(b => b.Title.Contains(searchString) || b.Author.Contains(searchString));
                ViewBag.CurrentSearch = searchString;
            }

            // 2. Lọc theo danh mục
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(b => b.CategoryId == categoryId.Value);
                ViewBag.CurrentCategory = categoryId;
            }

            // 3. Phân trang & sắp xếp
            int pageNumber = page ?? 1;
            var sortedQuery = query.OrderByDescending(b => b.CreatedAt);
            int totalItems = sortedQuery.Count();

            // NẾU LÀ GỌI API (JSON) -> Đạt tiêu chuẩn F02 API
            if (WantsJson)
            {
                var apiItems = sortedQuery.Skip((pageNumber - 1) * pageSize)
                                          .Take(pageSize)
                                          .Select(b => new
                                          {
                                              b.BookId,
                                              b.Title,
                                              b.Author,
                                              b.Price,
                                              b.StockQuantity,
                                              b.CoverImageUrl,
                                              b.CategoryId,
                                              CategoryName = b.Category.CategoryName
                                          })
                                          .ToList();

                return Json(new
                {
                    success = true,
                    totalItems = totalItems,
                    currentPage = pageNumber,
                    pageSize = pageSize,
                    totalPages = (int)Math.Ceiling((double)totalItems / pageSize),
                    data = apiItems
                }, JsonRequestBehavior.AllowGet);
            }

            // NẾU LÀ DUYỆT WEB HTML
            ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
            ViewBag.CategoriesDropdown = new SelectList(ViewBag.Categories, "CategoryId", "CategoryName", categoryId);

            var pagedBooks = sortedQuery.ToPagedList(pageNumber, pageSize);
            return View(pagedBooks);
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

    // GET: /Books/Details/5
    public ActionResult Details(int? id)
    {
        if (!id.HasValue)
        {
            if (WantsJson)
                return Json(new { success = false, message = "Mã sản phẩm không hợp lệ." }, JsonRequestBehavior.AllowGet);

            return RedirectToAction("Index");
        }

        var book = db.Books.Include("Category")
                           .FirstOrDefault(b => b.BookId == id.Value && b.IsActive);

        if (book == null)
        {
            if (WantsJson)
            {
                Response.StatusCode = 404;
                return Json(new { success = false, message = "Không tìm thấy sản phẩm hoặc sản phẩm đã ngừng kinh doanh." }, JsonRequestBehavior.AllowGet);
            }

            return HttpNotFound();
        }

        // NẾU LÀ GỌI API (JSON) -> Đạt tiêu chuẩn F03 API
        if (WantsJson)
        {
            return Json(new
            {
                success = true,
                data = new
                {
                    book.BookId,
                    book.Title,
                    book.Author,
                    book.Price,
                    book.StockQuantity,
                    book.CoverImageUrl,
                    book.CategoryId,
                    CategoryName = book.Category != null ? book.Category.CategoryName : null,
                    book.CreatedAt
                }
            }, JsonRequestBehavior.AllowGet);
        }

        // NẾU LÀ TRÌNH DUYỆT WEB: Lấy thêm 5 sách cùng danh mục đề xuất ở chân trang
        ViewBag.RelatedBooks = db.Books
            .Where(b => b.CategoryId == book.CategoryId && b.BookId != book.BookId && b.IsActive)
            .OrderByDescending(b => b.CreatedAt)
            .Take(5)
            .ToList();

        return View(book);
    }
}