using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using Fahasa.Models;

namespace Fahasa.Services
{
    public class UserRepository
    {
        private SqlConnection Connect()
        {
            var setting = ConfigurationManager.ConnectionStrings["FahasaDB"];
            if (setting == null) throw new ConfigurationErrorsException("Thiếu connection string FahasaDB.");
            return new SqlConnection(setting.ConnectionString);
        }

        public User FindByUsername(string username)
        {
            using (var connection = Connect())
            using (var command = new SqlCommand(@"SELECT UserId,Username,PasswordHash,FullName,Email,Phone,Role,IsActive,CreatedAt
FROM dbo.Users WHERE Username=@Username", connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new User {
                        UserId = reader.GetInt32(0), Username = reader.GetString(1), PasswordHash = reader.GetString(2),
                        FullName = reader.GetString(3), Email = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Phone = reader.IsDBNull(5) ? null : reader.GetString(5), Role = reader.GetString(6),
                        IsActive = reader.GetBoolean(7), CreatedAt = reader.GetDateTime(8)
                    };
                }
            }
        }

        public int Create(RegisterModel model)
        {
            string hash = PasswordService.Hash(model.Password);
            using (var connection = Connect())
            using (var command = new SqlCommand(@"INSERT INTO dbo.Users
(Username,PasswordHash,FullName,Email,Phone,Role,IsActive)
OUTPUT INSERTED.UserId VALUES (@Username,@Hash,@FullName,@Email,@Phone,N'Customer',1)", connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = model.Username;
                command.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = hash;
                command.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = model.FullName;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = model.Email;
                command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = (object)model.Phone ?? DBNull.Value;
                connection.Open();
                return (int)command.ExecuteScalar();
            }
        }
    }
}
