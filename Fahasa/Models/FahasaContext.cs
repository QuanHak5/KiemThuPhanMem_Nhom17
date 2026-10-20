using System.Data.Entity;

namespace Fahasa.Models
{
    public class FahasaContext : DbContext
    {
        public FahasaContext() : base("name=FahasaConnectionString") { }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Book> Books { get; set; }
    }
}