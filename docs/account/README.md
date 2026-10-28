# Phần tài khoản Fahasa của Lê Đình Vượng

Triển khai trên dự án chung ASP.NET MVC 5.2.9, .NET Framework 4.7.2. Phạm vi gồm đăng ký, đăng nhập, đăng xuất và kiểm tra trạng thái tài khoản. Các chức năng sách, giỏ hàng và đặt hàng do thành viên khác phụ trách.

## Chạy dự án

1. Chạy `01_Create_FahasaDB.sql` đã được cung cấp bằng SSMS để tạo database và bảng `Users`. Script không tạo tài khoản mẫu.
2. Trong Web.config, sửa connection string `FahasaDB` cho đúng SQL Server của máy. Giá trị hiện tại là `Data Source=.\SQLEXPRESS;Initial Catalog=FahasaDB;Integrated Security=True`. Tài khoản Windows chạy IIS Express phải có quyền truy cập database.
3. Mở solution bằng Visual Studio có workload ASP.NET and web development và .NET Framework 4.7.2 targeting pack. Restore NuGet Packages rồi Build Solution.
4. Chạy bằng IIS Express qua HTTPS, địa chỉ theo cấu hình dự án là `https://localhost:44391`. Nếu Visual Studio chọn cổng khác, dùng địa chỉ thực tế và cập nhật biến `baseUrl` trong Postman.
5. Mở `/Account/Register`, tạo tài khoản rồi vào `/Account/Login`. Thanh điều hướng hiển thị tên đăng nhập và nút đăng xuất sau khi xác thực thành công.

Các file trong gói là phần thay đổi so với dự án chung, không phải một dự án Visual Studio độc lập. Không thay thế dự án của thành viên khác bằng riêng thư mục này. Bản cập nhật đã được chuẩn bị theo cấu trúc hiện có; nếu namespace hoặc cấu hình thay đổi sau này thì cần đối chiếu khi ghép.

## Quy tắc dữ liệu

- Username: 3–50 ký tự ASCII gồm chữ, số hoặc `_`; duy nhất theo collation và ràng buộc UNIQUE của database.
- Password: 8–128 ký tự khi đăng ký; không cắt khoảng trắng; ConfirmPassword phải trùng. Mật khẩu được băm PBKDF2-HMAC-SHA256 với 600000 vòng và salt ngẫu nhiên 16 byte, lưu vừa cột PasswordHash NVARCHAR(255).
- FullName: bắt buộc, tối đa 100 ký tự. Email: bắt buộc, đúng định dạng, tối đa 254 ký tự.
- Phone: không bắt buộc; nếu nhập thì gồm 9–15 chữ số, có thể có dấu + ở đầu.
- Role và IsActive được máy chủ gán Customer và 1. Dữ liệu Role từ trình duyệt không được sử dụng.
- Tên đăng nhập trùng trả 409. Email trùng được chấp nhận vì schema được cung cấp không quy định email duy nhất.
- Không hỗ trợ mật khẩu văn bản thuần hoặc hash từ hệ thống khác. Nếu nhóm đã có dữ liệu mật khẩu cũ, phải thống nhất định dạng hoặc đặt lại mật khẩu trước khi dùng.

## Các endpoint cho Postman

Các endpoint là MVC action, nhận form `application/x-www-form-urlencoded`. Thêm header `Accept: application/json` cho Login, Register, Logout để nhận JSON. Giao diện trình duyệt nhận trang HTML hoặc chuyển hướng sau thành công.

| Method | Endpoint | Kết quả |
|---|---|---|
| GET | /Account/Csrf | 200, trả token và cookie chống giả mạo |
| POST | /Account/Register | 201 đăng ký; 400 dữ liệu/token sai; 409 tên trùng; 503 lỗi dữ liệu |
| POST | /Account/Login | 200 đăng nhập; 400 dữ liệu/token sai; 401 sai hoặc khóa; 503 lỗi dữ liệu |
| GET | /Account/Me | 200 thông tin công khai; 401 chưa đăng nhập hoặc bị khóa; 503 lỗi dữ liệu |
| POST | /Account/Logout | 200 đăng xuất; 400 token thiếu/sai |

Postman phải bật cookie jar. Gọi Csrf trước POST, truyền token qua trường `__RequestVerificationToken`. Lấy lại token sau mỗi lần đăng nhập/đăng xuất vì danh tính đã thay đổi. Không truyền mật khẩu qua query string. Cookie xác thực yêu cầu HTTPS, HttpOnly và SameSite=Lax; không có JWT/Bearer token. POST Logout cần token để chống đăng xuất giả mạo.

Import `Fahasa_Account.postman_collection.json`, đặt baseUrl, chạy toàn collection theo thứ tự một lượt. Collection tạo username mới theo thời gian; mỗi lượt chạy sẽ tạo thêm một tài khoản test trong database. Mật khẩu mẫu chỉ dùng cho môi trường kiểm thử. Không đặt ngưỡng thời gian phản hồi tùy ý làm tiêu chí Pass/Fail; ghi nhận thời gian thực tế và thống nhất ngưỡng cùng nhóm.

## Test Case bổ sung khi chạy hệ thống

| ID | Trường hợp | Kỳ vọng |
|---|---|---|
| REG01 | Đăng ký đầy đủ, hợp lệ | 201; lưu User; Role Customer; mật khẩu không ở dạng thuần |
| REG02 | Username trùng | 409; không thêm User |
| REG03 | Thiếu từng trường bắt buộc | 400; lỗi tương ứng; không thêm User |
| REG04 | Username 2, 3, 50, 51 ký tự | 400, 201, 201, 400 với các trường khác hợp lệ, tên chưa tồn tại |
| REG05 | Password 7, 8, 128, 129 ký tự | 400, 201, 201, 400 với tên mới mỗi lần |
| REG06 | Xác nhận mật khẩu không trùng | 400 |
| REG07 | Email không hợp lệ | 400 |
| REG08 | FullName chỉ khoảng trắng hoặc dài 101 ký tự | 400 |
| REG09 | Phone để trống hoặc sai định dạng | Chấp nhận khi trống; 400 khi sai |
| REG10 | Gửi thêm Role=Admin, IsActive=0 | Tài khoản vẫn Customer và IsActive=1 |
| LOG01 | Đúng tài khoản và mật khẩu | 200; có cookie; Me trả đúng User |
| LOG02 | Sai mật khẩu hoặc username không tồn tại | 401; thông báo chung; không cấp cookie mới |
| LOG03 | Khóa tài khoản test bằng SSMS rồi đăng nhập | 401; sau test mở khóa lại |
| LOG04 | Chuỗi SQL injection ở username | 401; không vượt xác thực |
| LOG05 | Thiếu username hoặc password | 400 |
| LOG06 | returnUrl trỏ ra website ngoài | Sau đăng nhập trình duyệt về Home, không chuyển ra ngoài |
| LOG07 | Logout rồi gọi Me | 200 Logout, 401 Me |
| SEC01 | Thiếu/sai CSRF token ở POST | 400, không thay đổi dữ liệu |
| SEC02 | GET Logout | Không đăng xuất; không chấp nhận HTTP GET |
| SEC03 | Xem JSON Login/Me | Không có Password hoặc PasswordHash |
| ERR01 | SQL Server không khả dụng | 503, không lộ connection string hoặc stack trace |

Ghi Response thực tế, HTTP Status, thời gian, Pass/Fail và bằng chứng cho từng ca khi chạy. Không coi danh sách kỳ vọng là kết quả kiểm thử thực tế.

## Kiểm tra kỹ thuật

Biên dịch và kiểm tra Razor bằng MSBuild với `/p:MvcBuildViews=true`. Mã `Tests/PasswordTests.cs` là chương trình console kiểm tra salt, xác minh mật khẩu, hash sai định dạng và DataAnnotations; biên dịch cùng Models/User.cs và Services/PasswordService.cs, tham chiếu System.ComponentModel.DataAnnotations.dll.

Các controller khác có thể dùng `[Authorize]` và `User.Identity.Name` để nhận diện username; cần truy vấn Users để lấy UserId và kiểm tra IsActive ở thao tác yêu cầu quyền. Chưa triển khai phân quyền Admin, quên mật khẩu, xác minh email hoặc hạn chế số lần đăng nhập. Nếu triển khai công khai cần bổ sung giới hạn đăng nhập trước khi đưa vào sử dụng.

Tài liệu Microsoft về chống giả mạo request: https://learn.microsoft.com/en-us/aspnet/web-api/overview/security/preventing-cross-site-request-forgery-csrf-attacks
