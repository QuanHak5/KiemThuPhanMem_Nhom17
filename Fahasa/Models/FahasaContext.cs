using System.Configuration;
using System.Data.Entity;

namespace Fahasa.Models
{
    public class FahasaContext : DbContext
    {
        public FahasaContext() : base(GetConnectionStringName()) { }

        private static string GetConnectionStringName()
        {
            if (ConfigurationManager.ConnectionStrings["FahasaConnectionString"] != null)
                return "name=FahasaConnectionString";
            if (ConfigurationManager.ConnectionStrings["FahasaDB"] != null)
                return "name=FahasaDB";
            return "name=FahasaConnectionString";
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
    }
}
