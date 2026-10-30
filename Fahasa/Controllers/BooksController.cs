using System.Linq;
using System.Net;
using System.Web.Mvc;
using Fahasa.Models;
using PagedList;

namespace Fahasa.Controllers
{
    public class BooksController : Controller
    {
        private FahasaContext db = new FahasaContext();

        public ActionResult Index(string searchString, int? categoryId, int? page)
        {
            var books = db.Books.Include("Category").Where(b => b.IsActive == true).AsQueryable();

            // Tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                books = books.Where(b => b.Title.Contains(searchString) || b.Author.Contains(searchString));
                ViewBag.CurrentSearch = searchString;
            }

            // Lọc danh mục
            if (categoryId.HasValue)
            {
                books = books.Where(b => b.CategoryId == categoryId.Value);
                ViewBag.CurrentCategory = categoryId;
            }

            ViewBag.Categories = new SelectList(db.Categories.Where(c => c.IsActive == true), "CategoryId", "CategoryName", categoryId);

            // Phân trang
            int pageSize = 8;
            int pageNumber = (page ?? 1);
            books = books.OrderByDescending(b => b.CreatedAt);

            return View(books.ToPagedList(pageNumber, pageSize));
        }

        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var book = db.Books.Include("Category").FirstOrDefault(b => b.BookId == id.Value && b.IsActive);
            if (book == null)
            {
                return HttpNotFound("Không tìm thấy sách yêu cầu.");
            }

            return View(book);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
