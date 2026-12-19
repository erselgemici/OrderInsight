using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;

namespace OrderInsight.Controllers
{
    public class StatisticsController : Controller
    {
        private readonly OrderInsightContext _context;
        private readonly IMemoryCache _cache;

        public StatisticsController(OrderInsightContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IActionResult Index()
        {
            ViewBag.CategoryCount = _context.Categories.Count();
            ViewBag.CustomerCount = _context.Customers.Count();
            ViewBag.ProductCount = _context.Products.Count();
            ViewBag.OrderCount = _context.Orders.Count();

            // Not: Burada ülke sayısı da ViewBag.CustomerCount'a yazılıyordu, yani müşteri sayısı kartı da ülke sayısını gösteriyordu.
            // Ayrı bir ViewBag (CountryCount) açıp düzelttim.
            ViewBag.CountryCount = _context.Customers.Select(x => x.CustomerCountry).Distinct().Count();
            ViewBag.CustomerCity = _context.Customers.Select(x => x.CustomerCity).Distinct().Count();

            ViewBag.OrderStatusByCompleted = _context.Orders.Where(x => x.OrderStatus == "Tamamlandı").Count();
            ViewBag.OrderStatusByCancelled = _context.Orders.Where(x => x.OrderStatus == "İptal Edildi").Count();

            // Not: Bu iki kart sabit tarihlere bakıyordu (Ekim 2025 ve 2025 yılı). Tarih ilerleyince anlamsız kalacağı için
            // "bu ay" ve "bu yıl" olacak şekilde dinamik yaptım. Ham SQL örneği dursun diye FromSql'i bıraktım,
            // ama tarihleri metne gömmek yerine parametre olarak gönderiyorum (FromSqlInterpolated bunu kendi yapıyor).
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);
            var yearStart = new DateTime(today.Year, 1, 1);

            ViewBag.ThisMonthOrders = _context.Orders
                .FromSqlInterpolated($"SELECT * FROM Orders WHERE OrderDate >= {monthStart} AND OrderDate < {nextMonthStart}")
                .Count();

            // Not: x.OrderDate.Year == 2025 yazınca SQL tarafında her satır için YEAR() hesaplanıyor ve index kullanılamıyor.
            // Tarih aralığı verince OrderDate index'i devreye giriyor.
            ViewBag.ThisYearOrders = _context.Orders.Where(x => x.OrderDate >= yearStart && x.OrderDate < yearStart.AddYears(1)).Count();

            ViewBag.MonthName = monthStart.ToString("MMMM");
            ViewBag.Year = today.Year;

            // Ürün tablosu boşsa Average() hata fırlatıyor, o yüzden önce kontrol ediyorum
            bool hasProduct = _context.Products.Any();
            ViewBag.AverageProductPrice = hasProduct ? _context.Products.Average(x => x.UnitPrice) : 0.0;
            ViewBag.AverageProductQuantity = hasProduct ? _context.Products.Average(x => x.StockQuantity) : 0.0;

            return View();
        }

        public IActionResult TextualStatistics()
        {
            // Not: Bu sorgular yüz binlerce siparişi grupluyor ve sonuçları dakikadan dakikaya pek değişmiyor.
            // Her sayfa açılışında yeniden hesaplamak yerine sonucu 5 dakikalığına bellekte (IMemoryCache) tutuyorum.
            // Karşılığında rakamlar en fazla 5 dakika geriden gelebiliyor; anlık olması gereken dashboard kartlarını önbelleğe almadım.
            var data = _cache.GetOrCreate("TextualStatistics", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return ComputeTextualStatistics();
            })!;

            // Hesaplanan değerleri view'ın okuduğu ViewData'ya aktarıyorum (ViewBag.X ile ViewData["X"] aynı şey)
            foreach (var item in data)
                ViewData[item.Key] = item.Value;

            return View();
        }

        private Dictionary<string, object?> ComputeTextualStatistics()
        {
            var data = new Dictionary<string, object?>();

            data["MostExpensiveProduct"] = _context.Products.Where(x => x.UnitPrice == (_context.Products.Max(x => x.UnitPrice))).Select(y => y.ProductName).FirstOrDefault();
            data["CheapestProduct"] = _context.Products.Where(x => x.UnitPrice == (_context.Products.Min(y => y.UnitPrice))).Select(z => z.ProductName).FirstOrDefault();
            data["TopStockProduct"] = _context.Products.OrderByDescending(x => x.StockQuantity).Take(1).Select(y => y.ProductName).FirstOrDefault();
            data["LowestStockProduct"] = _context.Products.OrderBy(x => x.StockQuantity).Take(1).Select(y => y.ProductName).FirstOrDefault();
            data["LastAddedProduct"] = _context.Products.OrderByDescending(x => x.ProductId).Take(1).Select(y => y.ProductName).FirstOrDefault();
            data["LastAddedCustomer"] = _context.Customers.OrderByDescending(x => x.CustomerId).Take(1).Select(y => y.CustomerName + " " + y.CustomerSurname).FirstOrDefault();

            data["TopPaymentMethod"] = _context.Orders.GroupBy(o => o.PaymentMethod).Select(g => new
            {
                PaymentMethod = g.Key,
                TotalOrders = g.Count(),
            }).OrderByDescending(x => x.TotalOrders).Select(y => y.PaymentMethod).FirstOrDefault();

            // Not: Ürün bazlı sorgularda önce ProductName'e göre gruplanıyordu, bu da her sipariş satırı için ürün tablosuna join demek.
            // ProductId'ye göre gruplayıp sadece kazanan Id'nin adını çekmek aynı sonucu çok daha ucuza veriyor.
            var productTotals = _context.Orders.GroupBy(o => o.ProductId).Select(g => new
            {
                ProductId = g.Key,
                TotalQuantity = g.Sum(o => o.Quantity)
            });

            var topOrderedProductId = productTotals.OrderByDescending(x => x.TotalQuantity).Select(x => x.ProductId).FirstOrDefault();
            var minOrderedProductId = productTotals.OrderBy(x => x.TotalQuantity).Select(x => x.ProductId).FirstOrDefault();
            data["TopOrderedProduct"] = GetProductName(topOrderedProductId);
            data["MinOrderedProduct"] = GetProductName(minOrderedProductId);

            data["TopCountry"] = _context.Orders.GroupBy(o => o.Customer.CustomerCountry).Select(g => new
            {
                Country = g.Key,
                TotalOrders = g.Count()
            })
           .OrderByDescending(x => x.TotalOrders).Select(x => x.Country).FirstOrDefault();

            data["TopCity"] = _context.Orders.GroupBy(o => o.Customer.CustomerCity).Select(g => new
            {
                City = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.City).FirstOrDefault();

            data["TopCategory"] = _context.Orders.GroupBy(o => o.Product.Category.CategoryName)
            .Select(g => new
            {
                CategoryName = g.Key,
                TotalSales = g.Sum(x => x.Quantity)
            }).OrderByDescending(x => x.TotalSales).Select(x => x.CategoryName).FirstOrDefault();

            data["LowestActiveCategory"] = _context.Orders.GroupBy(o => o.Product.Category.CategoryName)
          .Select(g => new
          {
              CategoryName = g.Key,
              TotalSales = g.Sum(x => x.Quantity)
          }).OrderBy(x => x.TotalSales).Select(x => x.CategoryName).FirstOrDefault();

            // Not: En çok sipariş veren müşteri ad-soyada göre gruplanarak bulunuyordu. Aynı ad-soyadı taşıyan
            // farklı müşteriler (ör. iki tane "Anna Müller") tek kişi gibi toplanıyordu. CustomerId'ye göre grupluyorum.
            var topCustomerId = _context.Orders.GroupBy(o => o.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.CustomerId).FirstOrDefault();

            data["TopCustomer"] = _context.Customers.Where(x => x.CustomerId == topCustomerId)
                .Select(x => x.CustomerName + " " + x.CustomerSurname).FirstOrDefault();

            var mostCompletedProductId = _context.Orders.Where(o => o.OrderStatus == "Tamamlandı").GroupBy(o => o.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                CompletedOrders = g.Count()
            }).OrderByDescending(x => x.CompletedOrders).Select(x => x.ProductId).FirstOrDefault();
            data["MostCompletedProduct"] = GetProductName(mostCompletedProductId);

            var topReturnedProductId = _context.Orders.Where(o => o.OrderStatus == "İptal Edildi").GroupBy(o => o.ProductId)
          .Select(g => new
          {
              ProductId = g.Key,
              CancelledOrders = g.Count()
          }).OrderByDescending(x => x.CancelledOrders).Select(x => x.ProductId).FirstOrDefault();
            data["TopReturnedProduct"] = GetProductName(topReturnedProductId);

            return data;
        }

        private string? GetProductName(int productId)
        {
            return _context.Products.Where(x => x.ProductId == productId).Select(x => x.ProductName).FirstOrDefault();
        }
    }
}

//Select * From Products Where UnitPrice=(Select Max(UnitPrice) From Products)
