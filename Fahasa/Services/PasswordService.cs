using System;
using System.Globalization;
using System.Security.Cryptography;

namespace Fahasa.Services
{
    // .NET Framework 4.7.2: PBKDF2-HMAC-SHA256, salt riêng cho mỗi tài khoản.
    public static class PasswordService
    {
        private const int Iterations = 600000;
        public static string Hash(string password)
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return "PBKDF2-SHA256$" + Iterations.ToString(CultureInfo.InvariantCulture) + "$" +
                    Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(kdf.GetBytes(32));
        }

        public static bool Verify(string password, string encoded)
        {
            if (password == null || string.IsNullOrEmpty(encoded)) return false;
            try
            {
                var parts = encoded.Split('$');
                int rounds;
                if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256" ||
                    !int.TryParse(parts[1], out rounds) || rounds < 600000 || rounds > 1200000) return false;
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                using (var kdf = new Rfc2898DeriveBytes(password, salt, rounds, HashAlgorithmName.SHA256))
                {
                    var actual = kdf.GetBytes(32);
                    int diff = 0;
                    for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                    return diff == 0;
                }
            }
            catch (FormatException) { return false; }
            catch (ArgumentException) { return false; }
        }
    }
}
