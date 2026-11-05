using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fahasa.Filters;
using Fahasa.Models;
using PagedList;

namespace Fahasa.Controllers
{
    [AdminAuthorize]
    public class AdminBooksController : Controller
    {
        private readonly FahasaContext db = new FahasaContext();

        private void FillCategories(int? selected)
        {
            ViewBag.Categories = new SelectList(
                db.Categories.Where(c => c.IsActive).OrderBy(c => c.CategoryName),
                "CategoryId", "CategoryName", selected);
        }

        // GET: AdminBooks  (hiển thị cả sách đã ẩn)
        public ActionResult Index(string searchString, int? page)
        {
            var books = db.Books.Include("Category").AsQueryable();
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                books = books.Where(b => b.Title.Contains(searchString) || b.Author.Contains(searchString));
                ViewBag.CurrentSearch = searchString;
            }
            return View(books.OrderByDescending(b => b.BookId).ToPagedList(page ?? 1, 10));
        }

        // GET: AdminBooks/Create
        [HttpGet]
        public ActionResult Create()
        {
            FillCategories(null);
            return View(new BookFormViewModel());
        }

        // POST: AdminBooks/Create
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(BookFormViewModel model, HttpPostedFileBase imageFile)
        {
            if (model.CategoryId.HasValue && !db.Categories.Any(c => c.CategoryId == model.CategoryId.Value))
                ModelState.AddModelError("CategoryId", "Thể loại không tồn tại.");

            if (!ModelState.IsValid)
            {
                FillCategories(model.CategoryId);
                return View(model);
            }

            // Xử lý upload ảnh
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string fileName = Path.GetFileName(imageFile.FileName);
                string folderPath = Server.MapPath("~/Images/Books/");

                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                string filePath = Path.Combine(folderPath, fileName);
                imageFile.SaveAs(filePath);

                // Gán đường dẫn ảnh mới vào model
                model.CoverImageUrl = "/Images/Books/" + fileName;
            }

            var book = new Book
            {
                CategoryId = model.CategoryId.Value,
                Title = model.Title.Trim(),
                Author = model.Author.Trim(),
                Price = model.Price.Value,
                StockQuantity = model.StockQuantity.Value,
                CoverImageUrl = string.IsNullOrWhiteSpace(model.CoverImageUrl) ? null : model.CoverImageUrl.Trim(),
                IsActive = model.IsActive
            };
            db.Books.Add(book);
            db.SaveChanges();

            TempData["Success"] = "Đã thêm sách '" + book.Title + "'.";
            return RedirectToAction("Index");
        }

        // GET: AdminBooks/Edit/5
        [HttpGet]
        public ActionResult Edit(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var book = db.Books.Find(id.Value);
            if (book == null) return HttpNotFound("Không tìm thấy sách.");

            FillCategories(book.CategoryId);
            return View(new BookFormViewModel
            {
                BookId = book.BookId,
                CategoryId = book.CategoryId,
                Title = book.Title,
                Author = book.Author,
                Price = book.Price,
                StockQuantity = book.StockQuantity,
                CoverImageUrl = book.CoverImageUrl,
                IsActive = book.IsActive
            });
        }

        // POST: AdminBooks/Edit
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(BookFormViewModel model, HttpPostedFileBase imageFile)
        {
            var book = db.Books.Find(model.BookId);
            if (book == null) return HttpNotFound("Không tìm thấy sách.");

            if (model.CategoryId.HasValue && !db.Categories.Any(c => c.CategoryId == model.CategoryId.Value))
                ModelState.AddModelError("CategoryId", "Thể loại không tồn tại.");

            if (!ModelState.IsValid)
            {
                FillCategories(model.CategoryId);
                return View(model);
            }

            // Xử lý upload ảnh
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string fileName = Path.GetFileName(imageFile.FileName);
                string folderPath = Server.MapPath("~/Images/Books/");

                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                string filePath = Path.Combine(folderPath, fileName);
                imageFile.SaveAs(filePath);

                // Cập nhật đường dẫn ảnh mới
                book.CoverImageUrl = "/Images/Books/" + fileName;
            }
            else
            {
                // Nếu không upload file mới, giữ lại đường dẫn cũ hoặc lấy giá trị text từ textbox
                book.CoverImageUrl = string.IsNullOrWhiteSpace(model.CoverImageUrl) ? null : model.CoverImageUrl.Trim();
            }

            book.CategoryId = model.CategoryId.Value;
            book.Title = model.Title.Trim();
            book.Author = model.Author.Trim();
            book.Price = model.Price.Value;
            book.StockQuantity = model.StockQuantity.Value;
            book.IsActive = model.IsActive;
            db.SaveChanges();

            TempData["Success"] = "Đã cập nhật sách '" + book.Title + "'.";
            return RedirectToAction("Index");
        }

        // GET: AdminBooks/Delete/5  (trang xác nhận)
        [HttpGet]
        public ActionResult Delete(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var book = db.Books.Include("Category").FirstOrDefault(b => b.BookId == id.Value);
            if (book == null) return HttpNotFound("Không tìm thấy sách.");
            return View(book);
        }

        // POST: AdminBooks/Delete/5  (xóa mềm)
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var book = db.Books.Find(id);
            if (book == null) return HttpNotFound("Không tìm thấy sách.");

            book.IsActive = false;
            db.SaveChanges();

            TempData["Success"] = "Đã ngừng kinh doanh sách '" + book.Title + "'. Bạn có thể bật lại trong trang Sửa.";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}