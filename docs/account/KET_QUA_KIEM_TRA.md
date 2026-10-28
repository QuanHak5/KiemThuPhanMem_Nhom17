# Kết quả kiểm tra phần tài khoản

Thực hiện ngày 25/10/2026 trên mã cập nhật từ dự án Fahasa của nhóm.

## Môi trường

- ASP.NET MVC 5.2.9, .NET Framework 4.7.2, Visual Studio 2022 MSBuild.
- Database thực tế: FahasaDB trên SQL Server .\SQLEXPRESS, Windows Authentication.
- HTTP: bản sao cùng mã nguồn chạy bằng IIS Express tại http://localhost:52419. Chỉ bản sao kiểm thử tắt yêu cầu Secure cookie để chạy HTTP cục bộ. Dự án gốc và Web.config bàn giao vẫn yêu cầu HTTPS.
- Tạo một tài khoản ngẫu nhiên phục vụ kiểm thử; đã xóa đúng tài khoản đó sau kiểm thử. Không dùng tài khoản của thành viên nhóm.

## Kết quả

13 kiểm tra console về mật khẩu và DataAnnotations: PASS.

16 kiểm tra HTTP và database: PASS.

| Kiểm tra | Kết quả thực tế |
|---|---|
| Trang đăng ký | 200, HTML có trường xác nhận mật khẩu |
| Trang đăng nhập | 200, HTML có CSRF token |
| Me khi chưa đăng nhập | 401 |
| Đăng ký hợp lệ | 201 |
| Tên đăng nhập trùng | 409 |
| Đăng ký dữ liệu thiếu và sai | 400 |
| Sai mật khẩu | 401 |
| Chuỗi SQL injection ở username | 401 |
| Đăng nhập hợp lệ | 200 |
| Gửi Role=Admin khi đăng ký | User vẫn có Role=Customer; JSON không có PasswordHash |
| Gọi Me sau đăng nhập | 200, trả đúng username qua cookie |
| PasswordHash trong database | Đúng tiền tố PBKDF2-SHA256 và 600000 vòng; khác mật khẩu gốc |
| Đăng xuất | 200 |
| Me sau đăng xuất | 401 |
| POST không có CSRF token | 400 |
| Đăng nhập tài khoản IsActive=0 | 401 |

## Biên dịch và giới hạn xác minh

C# biên dịch thành công trực tiếp trong dự án gốc. Toàn bộ C# và Razor biên dịch thành công trên bản sao trong workspace bằng MvcBuildViews=true.

Bước precompile Razor trực tiếp tại ổ V gặp lỗi CodeDom làm sai đường dẫn có dấu Kiểm thử thành Ki?m th?. Nếu gặp lỗi tương tự khi build/chạy trong Visual Studio, sao chép cả thư mục solution vào đường dẫn không dấu, ví dụ C:\Projects\Fahasa, rồi restore và build lại.

Các kiểm tra HTTP được chạy bằng script PowerShell, chưa chạy bằng giao diện Postman. Collection bàn giao đã được kiểm tra cấu trúc JSON và có 14 request để chạy lại. Chưa kiểm tra cookie qua HTTPS thực tế, tải đồng thời, hiệu suất theo ngưỡng, mọi giá trị biên trong README hoặc quy trình mua hàng của các thành viên khác. Các mục chưa chạy không được coi là PASS.
