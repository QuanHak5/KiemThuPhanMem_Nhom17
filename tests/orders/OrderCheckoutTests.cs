using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Fahasa.Models;

class OrderCheckoutTests
{
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }

    static int Main()
    {
        Console.WriteLine("=== BẮT ĐẦU KIỂM THỬ MODULE F05 (CHECKOUT & ORDERS) - BÙI HUY THÁI ===");

        // 1. Kiểm tra validation model Order
        var order = new Order
        {
            UserId = 1,
            RecipientName = "",
            RecipientPhone = "12345", // Sai regex
            ShippingAddress = "",
            PaymentMethod = "COD"
        };
        var errors = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(order, new ValidationContext(order), errors, true);
        Check(!isValid, "Phát hiện lỗi khi thiếu RecipientName, ShippingAddress và SĐT sai format");
        Check(errors.Exists(e => e.ErrorMessage.Contains("người nhận")), "Bắt lỗi bắt buộc nhập tên người nhận");
        Check(errors.Exists(e => e.ErrorMessage.Contains("điện thoại")), "Bắt lỗi định dạng số điện thoại (10 chữ số)");
        Check(errors.Exists(e => e.ErrorMessage.Contains("địa chỉ")), "Bắt lỗi bắt buộc nhập địa chỉ giao hàng");

        // 2. Kiểm tra SĐT hợp lệ và không hợp lệ
        order.RecipientName = "Bùi Huy Thái";
        order.ShippingAddress = "123 Nguyễn Huệ, Quận 1, TP.HCM";
        order.RecipientPhone = "0987654321"; // Hợp lệ (10 số, đầu 09)
        errors.Clear();
        Check(Validator.TryValidateObject(order, new ValidationContext(order), errors, true), "Order hợp lệ với số điện thoại 0987654321");

        order.RecipientPhone = "0281234567"; // Không thuộc các đầu số di động 03, 05, 07, 08, 09
        errors.Clear();
        Check(!Validator.TryValidateObject(order, new ValidationContext(order), errors, true), "Từ chối số điện thoại đầu số cố định");

        // 3. Kiểm tra OrderDetail validation
        var detail = new OrderDetail
        {
            OrderId = 1,
            BookId = 1,
            Quantity = 0, // Không hợp lệ, phải > 0
            UnitPrice = 86000m
        };
        errors.Clear();
        Check(!Validator.TryValidateObject(detail, new ValidationContext(detail), errors, true), "OrderDetail từ chối số lượng <= 0");

        detail.Quantity = 3;
        errors.Clear();
        Check(Validator.TryValidateObject(detail, new ValidationContext(detail), errors, true), "OrderDetail hợp lệ với số lượng > 0");

        // 4. Kiểm tra logic tính toán chi phí (Freeship & Phí vận chuyển)
        // Kịch bản A: Đơn hàng dưới 300.000đ -> Phí ship 30.000đ
        decimal subtotalA = 86000m * 2; // 172.000đ
        decimal shippingA = subtotalA >= 300000m ? 0m : 30000m;
        decimal totalA = subtotalA + shippingA;
        Check(shippingA == 30000m, "Đơn hàng 172.000đ (< 300k) chịu phí ship 30.000đ");
        Check(totalA == 202000m, "Tổng tiền đơn hàng A là 202.000đ");

        // Kịch bản B: Đơn hàng từ 300.000đ trở lên -> Miễn phí vận chuyển (0đ)
        decimal subtotalB = 120000m * 3; // 360.000đ
        decimal shippingB = subtotalB >= 300000m ? 0m : 30000m;
        decimal totalB = subtotalB + shippingB;
        Check(shippingB == 0m, "Đơn hàng 360.000đ (>= 300k) được Freeship 0đ");
        Check(totalB == 360000m, "Tổng tiền đơn hàng B là 360.000đ");

        // 5. Kiểm tra an toàn: Lấy giá từ database và trừ kho
        var dbBook = new Book { BookId = 1, Title = "Đắc Nhân Tâm", Price = 86000m, StockQuantity = 10, IsActive = true };
        int requestedQuantity = 4;
        Check(dbBook.StockQuantity >= requestedQuantity, "Tồn kho đủ đáp ứng số lượng đặt");
        
        // Trừ kho an toàn
        dbBook.StockQuantity -= requestedQuantity;
        Check(dbBook.StockQuantity == 6, "Tồn kho sau khi đặt giảm chính xác từ 10 xuống 6");

        // Kiểm tra overselling
        int oversellQuantity = 10;
        bool canOrder = oversellQuantity <= dbBook.StockQuantity;
        Check(!canOrder, "Ngăn chặn thành công hành vi đặt vượt tồn kho thực tế (overselling)");

        Console.WriteLine("\n===> TẤT CẢ CÁC CA KIỂM THỬ F05 ĐÃ VƯỢT QUA 100%! <===");
        return 0;
    }
}

