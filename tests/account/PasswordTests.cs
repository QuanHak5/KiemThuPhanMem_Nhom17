using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Fahasa.Models;
using Fahasa.Services;

class PasswordTests
{
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }
    static int Main()
    {
        var first = PasswordService.Hash("Vuong_Test_2026!");
        var second = PasswordService.Hash("Vuong_Test_2026!");
        Check(first != second, "Random salts");
        Check(first.Length <= 255, "Fits Users.PasswordHash");
        Check(PasswordService.Verify("Vuong_Test_2026!", first), "Correct password");
        Check(!PasswordService.Verify("wrong", first), "Wrong password");
        Check(!PasswordService.Verify("Vuong_Test_2026! ", first), "Password spaces preserved");
        Check(!PasswordService.Verify("x", "plain-password"), "Reject plaintext");
        Check(!PasswordService.Verify("x", "PBKDF2-SHA256$600000$bad$bad"), "Reject malformed hash");
        Check(!PasswordService.Verify(null, first), "Reject null password");
        Check(!PasswordService.Verify("x", "PBKDF2-SHA256$2147483647$AA==$AA=="), "Bound hash iteration count");
        var model = new RegisterModel { Username = "vuong_test", Password = "Vuong_Test_2026!",
            ConfirmPassword = "different", FullName = "Lê Đình Vượng", Email = "invalid" };
        var errors = new List<ValidationResult>();
        Check(!Validator.TryValidateObject(model, new ValidationContext(model), errors, true), "Reject invalid registration");
        Check(errors.Exists(e => e.ErrorMessage.Contains("khớp")), "Confirm password validated");
        Check(errors.Exists(e => e.ErrorMessage.Contains("Email")), "Email validated");
        model.Email = "vuong@example.test"; model.ConfirmPassword = model.Password;
        errors.Clear();
        Check(Validator.TryValidateObject(model, new ValidationContext(model), errors, true), "Valid registration attributes");
        return 0;
    }
}
