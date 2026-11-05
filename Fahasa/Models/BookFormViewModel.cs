using System.ComponentModel.DataAnnotations;

namespace Fahasa.Models
{
    public class BookFormViewModel
    {
        public int BookId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thể loại.")]
        [Display(Name = "Thể loại")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sách.")]
        [StringLength(200, ErrorMessage = "Tên sách tối đa 200 ký tự.")]
        [Display(Name = "Tên sách")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tác giả.")]
        [StringLength(100, ErrorMessage = "Tên tác giả tối đa 100 ký tự.")]
        [Display(Name = "Tác giả")]
        public string Author { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá.")]
        [Range(0, 99999999, ErrorMessage = "Giá phải từ 0 đến 99.999.999.")]
        [Display(Name = "Giá bán (đ)")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng tồn kho.")]
        [Range(0, 100000, ErrorMessage = "Tồn kho phải từ 0 đến 100.000.")]
        [Display(Name = "Tồn kho")]
        public int? StockQuantity { get; set; }

        [StringLength(500, ErrorMessage = "Đường dẫn ảnh tối đa 500 ký tự.")]
        [RegularExpression(@"^(https?://|/).*$", ErrorMessage = "Ảnh bìa phải bắt đầu bằng http://, https:// hoặc /.")]
        [Display(Name = "Link ảnh bìa")]
        public string CoverImageUrl { get; set; }

        [Display(Name = "Đang kinh doanh")]
        public bool IsActive { get; set; } = true;
    }
}