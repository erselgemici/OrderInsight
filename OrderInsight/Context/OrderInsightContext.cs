using Microsoft.EntityFrameworkCore;
using OrderInsight.Entities;

namespace OrderInsight.Context
{
    public class OrderInsightContext : DbContext
    {
        public OrderInsightContext(DbContextOptions<OrderInsightContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Message> Messages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Not: Dashboard'daki sorguların neredeyse hepsi OrderDate'e göre filtreliyor (bugün, son 7 gün, son 6 ay...).
            // Yüz binlerce satırda index olmadan her sorgu tüm tabloyu tarıyordu, o yüzden OrderDate'e index ekledim.
            modelBuilder.Entity<Order>().HasIndex(x => x.OrderDate);

            // Not: Durum ve ödeme yöntemi kısa metinler. nvarchar(max) kalınca index'e dahil edilemiyor,
            // uzunluk verince hem tablo küçülüyor hem de gruplama sorguları rahatlıyor.
            modelBuilder.Entity<Order>().Property(x => x.OrderStatus).HasMaxLength(30);
            modelBuilder.Entity<Order>().Property(x => x.PaymentMethod).HasMaxLength(30);
            modelBuilder.Entity<Order>().HasIndex(x => x.OrderStatus);

            modelBuilder.Entity<Customer>().Property(x => x.CustomerCountry).HasMaxLength(60);
            modelBuilder.Entity<Customer>().Property(x => x.CustomerCity).HasMaxLength(60);
            modelBuilder.Entity<Customer>().HasIndex(x => new { x.CustomerCountry, x.CustomerCity });
        }
    }
}
