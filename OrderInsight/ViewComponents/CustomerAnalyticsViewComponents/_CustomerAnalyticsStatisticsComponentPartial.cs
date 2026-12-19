using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsStatisticsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IMemoryCache _cache;

        public _CustomerAnalyticsStatisticsComponentPartial(OrderInsightContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IViewComponentResult Invoke()
        {
            // Sonuç 5 dakikalığına bellekte tutuluyor (nedeni StatisticsController.TextualStatistics içindeki notta yazıyor)
            var data = _cache.GetOrCreate("CustomerStatistics", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return ComputeCustomerStatistics();
            })!;

            // Hesaplanan değerleri view'ın okuduğu ViewData'ya aktarıyorum (ViewBag.X ile ViewData["X"] aynı şey)
            foreach (var item in data)
                ViewData[item.Key] = item.Value;

            return View();
        }

        private Dictionary<string, object?> ComputeCustomerStatistics()
        {
            var data = new Dictionary<string, object?>();

            // Not: Ad-soyada göre gruplanınca adaş müşteriler tek kişi gibi toplanıyordu, CustomerId'ye göre grupluyorum.
            var topCustomerId = _context.Orders.GroupBy(o => o.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.CustomerId).FirstOrDefault();

            data["TopCustomer"] = _context.Customers.Where(x => x.CustomerId == topCustomerId)
                .Select(x => x.CustomerName + " " + x.CustomerSurname).FirstOrDefault();

            data["TopCity"] = _context.Orders.GroupBy(o => o.Customer.CustomerCity).Select(g => new
            {
                City = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.City).FirstOrDefault();

            // DateTime.Now.AddDays(-30) sorgunun içinde yazılınca çevrilirken sorun çıkarabiliyor, dışarıda değişkene aldım
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);
            data["Last30DaysOrderCount"] = _context.Orders.Where(o => o.OrderDate >= thirtyDaysAgo).Select(o => o.CustomerId).Distinct().Count();

            data["TopPaymentMethod"] = _context.Orders.GroupBy(o => o.PaymentMethod).Select(g => new
            {
                PaymentMethod = g.Key,
                TotalOrders = g.Count(),
            }).OrderByDescending(x => x.TotalOrders).Select(y => y.PaymentMethod).FirstOrDefault();

            return data;
        }
    }
}
