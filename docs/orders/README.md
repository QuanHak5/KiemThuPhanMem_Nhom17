# Module F05 – Thanh toán & Đặt hàng (Checkout & Orders) - Bùi Huy Thái

Tài liệu thiết kế và hướng dẫn kiểm thử cho Module F05: Thanh toán/Đặt hàng của hệ thống Fahasa BookStore (ASP.NET MVC 5.2.9, .NET Framework 4.7.2, Entity Framework 6).

---

## 1. Tổng quan Module F05

Module F05 đảm nhận quy trình toàn trình từ khi khách hàng trong giỏ hàng bấm **"Tiến hành thanh toán"** hoặc bấm **"Mua ngay"** từ chi tiết sách cho tới khi hoàn tất lưu trữ đơn hàng an toàn vào cơ sở dữ liệu `FahasaDB`.

### Các file chính phụ trách:
- **Models:**
  - `Order.cs`: Ánh xạ bảng `dbo.Orders` với đầy đủ ràng buộc DataAnnotations (RecipientName, RecipientPhone, ShippingAddress, Subtotal, ShippingFee, DiscountAmount, TotalAmount, PaymentMethod, PaymentStatus, OrderStatus).
  - `OrderDetail.cs`: Ánh xạ bảng `dbo.OrderDetails` với `LineTotal` được đánh dấu `[DatabaseGenerated(DatabaseGeneratedOption.Computed)]` để tương thích cột PERSISTED trong SQL Server.
  - `CartItem.cs`: Dữ liệu mục sách trong giỏ hàng session.
  - `FahasaContext.cs`: Bổ sung `DbSet<Order> Orders` và `DbSet<OrderDetail> OrderDetails`, hỗ trợ cả 2 connection string `FahasaConnectionString` và `FahasaDB`.
- **Controllers:**
  - `OrdersController.cs`:
    - `Checkout` (GET): Hiển thị form giao hàng và tóm tắt giỏ hàng, đồng bộ giá mới nhất và cảnh báo tồn kho từ database.
    - `Checkout` (POST): Xử lý đặt hàng an toàn tuyệt đối (tính lại giá từ DB, kiểm tra tồn kho, trừ kho an toàn, lưu đơn trong Transaction).
    - `Success` (GET): Hiển thị thông báo đặt hàng thành công, mã đơn `#FHS-{OrderId}`, thông tin chi tiết và hướng dẫn thanh toán.
    - `Index` (GET): Lịch sử đơn hàng của khách hàng.
    - `Details` (GET): Xem chi tiết đơn hàng đã đặt.
- **Views:**
  - `Views/Orders/Checkout.cshtml`: Giao diện 2 cột chuẩn thương mại điện tử Fahasa (Thông tin giao hàng, Phương thức thanh toán, Tóm tắt giỏ hàng, Chi phí).
  - `Views/Orders/Success.cshtml`: Giao diện chúc mừng đặt hàng thành công, mã đơn hàng, bảng chi tiết sản phẩm, chi phí và nút in đơn hàng.
  - `Views/Orders/Index.cshtml`: Bảng danh sách lịch sử đơn hàng.
  - `Views/Orders/Details.cshtml`: Trang chi tiết đơn hàng.

---

## 2. Quy tắc nghiệp vụ & An toàn tính toán (Business Security)

1. **Bảo mật giá tiền (Price Tampering Prevention):**
   - Không tin tưởng hoặc sử dụng bất kỳ giá tiền (`UnitPrice`, `Price`, `Subtotal`, `TotalAmount`) do phía Client/Trình duyệt gửi lên.
   - Với mỗi sản phẩm trong giỏ, truy vấn trực tiếp từ `db.Books` theo `BookId` để lấy đơn giá thực tế:
     $$Subtotal = \sum (Book_{Price} \times Quantity)$$
2. **Chống bán vượt tồn kho (Overselling Prevention):**
   - Trước khi lập đơn, kiểm tra thời gian thực: `if (book.StockQuantity < item.Quantity)` $\rightarrow$ Báo lỗi và hủy tiến trình.
   - Khi thỏa mãn, trừ tồn kho ngay trong transaction: `book.StockQuantity -= item.Quantity`.
3. **Chính sách tính phí vận chuyển chuẩn Fahasa:**
   - Đơn hàng có `Subtotal >= 300.000đ` $\rightarrow$ **Miễn phí vận chuyển (0đ)**.
   - Đơn hàng có `Subtotal < 300.000đ` $\rightarrow$ Phí vận chuyển tiêu chuẩn là **30.000đ**.
   - Tổng thanh toán:
     $$TotalAmount = \max(0, Subtotal + ShippingFee - DiscountAmount)$$
4. **Tính toàn vẹn dữ liệu (ACID Transaction):**
   - Sử dụng `db.Database.BeginTransaction()`.
   - Lưu `Order` $\rightarrow$ Lấy `OrderId` tự sinh $\rightarrow$ Lưu danh sách `OrderDetails` $\rightarrow$ Cập nhật `StockQuantity` của sách $\rightarrow$ `Commit()`.
   - Nếu xảy ra bất kỳ ngoại lệ nào $\rightarrow$ `Rollback()` toàn bộ, dữ liệu và kho sách giữ nguyên trạng.
5. **Xóa giỏ hàng:**
   - Sau khi transaction thành công, giải phóng giỏ hàng: `Session["Cart"] = null;`
6. **Kiểm soát truy cập (Access Control / IDOR Prevention):**
   - Bắt buộc đăng nhập (`Request.IsAuthenticated`) để gắn `UserId` hợp lệ theo ràng buộc khóa ngoại `FK_Orders_Users`.
   - Khách hàng chỉ có thể xem đơn hàng của chính mình (kiểm tra `order.UserId == currentUser.UserId`).

---

## 3. Hướng dẫn chạy & Kiểm thử

1. **Khởi chạy Database:**
   - Script tạo database `01_Create_FahasaDB.sql` đã được đặt tại thư mục `docs/`.
   - Mở SSMS hoặc chạy lệnh tạo database trên SQL LocalDB / SQLEXPRESS.
2. **Cấu hình Web.config:**
   - Cả 2 connection string `FahasaConnectionString` và `FahasaDB` đã được cấu hình đồng nhất về `(localdb)\MSSQLLocalDB` (hoặc `.\SQLEXPRESS`).
3. **Chạy Unit Test:**
   - File kiểm thử tự động: `tests/orders/OrderCheckoutTests.cs`.
   - Biên dịch và chạy bằng Roslyn compiler để kiểm tra 15/15 ca kiểm thử logic nghiệp vụ.
4. **Chạy ứng dụng:**
   - Nhấn F5 trong Visual Studio (IIS Express).
   - Đăng ký/Đăng nhập tài khoản tại `/Account/Login`.
   - Vào danh mục sách `/Books`, chọn sách bấm "Xem chi tiết" hoặc "Thêm vào giỏ" / "Mua ngay".
   - Vào `/Orders/Checkout`, điền thông tin người nhận, chọn phương thức thanh toán và bấm "Xác nhận đặt hàng".
   - Kiểm tra trang `/Orders/Success` và lịch sử đơn hàng tại `/Orders`.

