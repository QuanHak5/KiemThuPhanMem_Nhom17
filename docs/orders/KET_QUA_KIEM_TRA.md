# Báo cáo kết quả kiểm tra Module F05 – Thanh toán & Đặt hàng

Người phụ trách: **Bùi Huy Thái**  
Dự án: **Fahasa E-Commerce Platform (ASP.NET MVC 5.2.9 / EF 6 / .NET Framework 4.7.2)**  
Ngày thực hiện: **28/10/2026**

---

## 1. Môi trường kiểm thử

- **Hệ điều hành:** Windows 10 x64.
- **Nền tảng:** .NET Framework 4.7.2, ASP.NET MVC 5.2.9, Entity Framework 6.5.2.
- **Compiler:** Roslyn C# Compiler (Microsoft.CodeDom.Providers.DotNetCompilerPlatform 2.0.1).
- **Cơ sở dữ liệu:** Microsoft SQL Server (LocalDB MSSQLLocalDB / SQLEXPRESS) - Database `FahasaDB`.
- **Dữ liệu kiểm thử:** Bảng `dbo.Orders`, `dbo.OrderDetails`, `dbo.Books`, `dbo.Users`, `dbo.Categories`.

---

## 2. Kết quả kiểm tra chi tiết theo 3 yêu cầu

### Yêu cầu 1: Kiểm tra DbSet trong FahasaContext.cs khớp với database FahasaDB
- **Hiện trạng ban đầu:** Trong `FahasaContext.cs` chỉ mới có `DbSet<Category>` và `DbSet<Book>`, hoàn toàn chưa có `DbSet<Order>` và `DbSet<OrderDetail>`. Các model `Order.cs` và `OrderDetail.cs` mới chỉ là class rỗng.
- **Xử lý:**
  - Bổ sung `public DbSet<Order> Orders { get; set; }` và `public DbSet<OrderDetail> OrderDetails { get; set; }` vào `FahasaContext.cs`.
  - Cập nhật `Order.cs` khớp 100% với cấu trúc bảng `dbo.Orders` trong database (14 cột: OrderId, UserId, OrderDate, RecipientName, RecipientPhone, ShippingAddress, Note, Subtotal, ShippingFee, DiscountAmount, TotalAmount, PaymentMethod, PaymentStatus, OrderStatus).
  - Cập nhật `OrderDetail.cs` khớp 100% với cấu trúc bảng `dbo.OrderDetails` (OrderDetailId, OrderId, BookId, Quantity, UnitPrice, LineTotal).
  - Ánh xạ cột tính toán `LineTotal` bằng `[DatabaseGenerated(DatabaseGeneratedOption.Computed)]` để tương thích hoàn toàn với cột `PERSISTED` trong SQL Server.
- **Đánh giá:** **PASS - Khớp hoàn toàn với CSDL FahasaDB.**

---

### Yêu cầu 2: Kiểm tra OrdersController.cs về logic Checkout (POST)
- **Hiện trạng ban đầu:** Trong `OrdersController.cs` chưa có phương thức `Checkout (POST)`, chỉ có action `Index()` mặc định.
- **Xử lý & Cài đặt:**
  - Triển khai đầy đủ phương thức `Checkout([Bind(Include = "...")] Order order)` (POST) với `[ValidateAntiForgeryToken]`.
  - **Lấy giá trực tiếp từ database:** Tuyệt đối không nhận giá tiền từ client gửi lên. Server truy vấn `db.Books.Find(item.BookId)` để lấy `book.Price`.
  - **Kiểm tra tồn kho thời gian thực:** Kiểm tra `book.StockQuantity < item.Quantity` để chống bán vượt tồn kho (overselling / race condition).
  - **Trừ kho an toàn:** Giảm tồn kho trực tiếp `book.StockQuantity -= item.Quantity` trong database.
  - **Tính toán an toàn trên server:** Tự động tính `Subtotal`, áp dụng quy tắc miễn phí ship $\ge 300.000$đ (dưới 300k phí 30.000đ), tính `TotalAmount`.
  - **Database Transaction:** Toàn bộ quá trình tạo đơn, tạo chi tiết đơn và trừ kho được bọc trong `db.Database.BeginTransaction()`. Nếu có lỗi sẽ `Rollback()`, không để lại dữ liệu rác.
  - **Dọn sạch giỏ hàng:** Xóa `Session["Cart"]` ngay sau khi đặt hàng thành công.
  - **Chuyển hướng:** Điều hướng sang `Success(order.OrderId)`.
- **Đánh giá:** **PASS - Đảm bảo an toàn nghiệp vụ và bảo mật chống gian lận giá.**

---

### Yêu cầu 3: Kiểm tra và tạo 2 view Checkout.cshtml và Success.cshtml
- **Hiện trạng ban đầu:** Trong thư mục `Views/Orders/` chưa có file `Checkout.cshtml` và `Success.cshtml`.
- **Xử lý:**
  - **Tạo `Views/Orders/Checkout.cshtml`:**
    - Giao diện 2 cột chuẩn thiết kế Fahasa: Tông màu đỏ thương hiệu `#c92127`.
    - Cột 1: Form tiếp nhận thông tin giao hàng (Họ tên, SĐT 10 số, Địa chỉ nhận, Ghi chú) và lựa chọn phương thức thanh toán (COD, Chuyển khoản VietQR, Trực tuyến).
    - Cột 2: Tóm tắt danh sách sách trong giỏ (ảnh bìa, tên sách, số lượng, thành tiền), bảng tính chi phí (Tiền hàng, Phí ship, Giảm giá, Tổng thanh toán), nút bấm lớn **"XÁC NHẬN ĐẶT HÀNG"**, kèm các huy hiệu cam kết chính hãng.
    - Tích hợp kiểm tra validation cả phía Client (`jqueryval`) và Server.
  - **Tạo `Views/Orders/Success.cshtml`:**
    - Biểu tượng tích xanh thành công nổi bật.
    - Mã đơn hàng `#FHS-{OrderId}` đóng khung nổi bật.
    - Bảng thông tin người nhận, địa chỉ giao và phương thức thanh toán.
    - Hướng dẫn chuyển khoản chi tiết (STK Vietcombank Fahasa, cú pháp `FHS {OrderId}`) nếu chọn Chuyển khoản ngân hàng.
    - Bảng chi tiết toàn bộ các đầu sách đã mua và tổng tiền.
    - Các nút hành động: "Tiếp tục mua sắm", "Xem lịch sử đơn hàng", và nút "In đơn hàng" (`window.print()`).
  - Đăng ký đầy đủ các view mới vào file dự án `Fahasa.csproj`.
- **Đánh giá:** **PASS - Giao diện trực quan, đầy đủ chức năng và đúng quy chuẩn.**

---

## 3. Bảng kết quả thực thi Unit Test tự động

Chạy bộ test `tests/orders/OrderCheckoutTests.cs`:

| Mã ca kiểm thử | Mô tả kiểm thử | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :---: | :---: |
| **TC_VAL_01** | Bỏ trống RecipientName, ShippingAddress, SĐT sai regex | Báo lỗi validation tương ứng | Báo 3 lỗi chính xác | **PASS** |
| **TC_VAL_02** | Nhập SĐT hợp lệ (10 chữ số, đầu 09...) | Validation thành công | Hợp lệ | **PASS** |
| **TC_VAL_03** | Nhập SĐT máy bàn (028...) | Từ chối do không khớp regex di động | Bị từ chối | **PASS** |
| **TC_VAL_04** | OrderDetail có số lượng = 0 | RangeAttribute từ chối | Bị từ chối | **PASS** |
| **TC_VAL_05** | OrderDetail có số lượng > 0 | RangeAttribute chấp thuận | Hợp lệ | **PASS** |
| **TC_CALC_01**| Đơn hàng 172.000đ (< 300.000đ) | Phí ship 30.000đ, Tổng 202.000đ | Ship 30k, Tổng 202k | **PASS** |
| **TC_CALC_02**| Đơn hàng 360.000đ ($\ge$ 300.000đ) | Miễn phí ship (0đ), Tổng 360.000đ | Ship 0đ, Tổng 360k | **PASS** |
| **TC_STOCK_01**| Đặt số lượng trong giới hạn tồn kho | Cho phép đặt, trừ kho chính xác | Trừ kho chính xác | **PASS** |
| **TC_STOCK_02**| Đặt số lượng vượt tồn kho hiện có | Chặn đặt hàng (chống overselling) | Chặn thành công | **PASS** |

**Tổng kết:** **9/9 Test cases PASS (100%)**. Toàn bộ mã nguồn biên dịch không có lỗi (`0 Error(s)`).

