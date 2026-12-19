using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Entities;

namespace OrderInsight.Context
{
    // Not: Giriş sistemi eklenince context'i IdentityDbContext'ten türettim. Böylece kullanıcı ve rol tabloları
    // (AspNetUsers, AspNetRoles...) aynı veritabanında, aynı migration'larla yönetiliyor.
    public class OrderInsightContext : IdentityDbContext<AppUser, AppRole, int>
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
        public DbSet<CustomerAnalysis> CustomerAnalyses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Identity tablolarının ayarları base sınıfta yapılıyor, bu satır silinirse migration hata verir
            base.OnModelCreating(modelBuilder);

            // Not: Dashboard'daki sorguların neredeyse hepsi OrderDate'e göre filtreliyor (bugün, son 7 gün, son 6 ay...).
            // Yüz binlerce satırda index olmadan her sorgu tüm tabloyu tarıyordu, o yüzden OrderDate'e index ekledim.
            //
            // Sonradan: Sadece OrderDate index'i yetmedi. "Şu tarih aralığındaki siparişleri duruma göre say" sorgusunda
            // SQL Server tarihe göre satırları bulduktan sonra her satırın durumunu okumak için tabloya tek tek geri dönüyordu
            // (key lookup) ve sorgu 30 saniyede bitmeyip zaman aşımına düşüyordu. Durumu da index'e ekledim;
            // artık bu sorguların cevabı tabloya hiç gitmeden doğrudan index'ten okunuyor (covering index).
            // CustomerId'yi de index'e dahil ettim (INCLUDE): haritadaki ülke karşılaştırması ve aylık müşteri sayıları
            // tarih aralığındaki siparişlerin müşterisine bakıyor, onlar da tabloya gitmeden cevaplanıyor.
            modelBuilder.Entity<Order>()
                .HasIndex(x => new { x.OrderDate, x.OrderStatus })
                .IncludeProperties(x => x.CustomerId);

            // Not: Durum ve ödeme yöntemi kısa metinler. nvarchar(max) kalınca index'e dahil edilemiyor,
            // uzunluk verince hem tablo küçülüyor hem de gruplama sorguları rahatlıyor.
            modelBuilder.Entity<Order>().Property(x => x.OrderStatus).HasMaxLength(30);
            modelBuilder.Entity<Order>().Property(x => x.PaymentMethod).HasMaxLength(30);
            modelBuilder.Entity<Order>().HasIndex(x => x.OrderStatus);

            modelBuilder.Entity<Customer>().Property(x => x.CustomerCountry).HasMaxLength(60);
            modelBuilder.Entity<Customer>().Property(x => x.CustomerCity).HasMaxLength(60);
            modelBuilder.Entity<Customer>().Property(x => x.CustomerGender).HasMaxLength(10);
            modelBuilder.Entity<Customer>().HasIndex(x => new { x.CustomerCountry, x.CustomerCity });

            // Bir müşterinin belli türdeki analizi tek sorguda bulunabilsin
            modelBuilder.Entity<CustomerAnalysis>().Property(x => x.AnalysisType).HasMaxLength(20);
            modelBuilder.Entity<CustomerAnalysis>().HasIndex(x => new { x.CustomerId, x.AnalysisType });
        }
    }
}
