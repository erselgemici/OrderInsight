using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsMainStatisticsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IMemoryCache _cache;

        public _CustomerAnalyticsMainStatisticsComponentPartial(OrderInsightContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IViewComponentResult Invoke()
        {
            // Sonuç 5 dakikalığına bellekte tutuluyor (nedeni StatisticsController.TextualStatistics içindeki notta yazıyor)
            var data = _cache.GetOrCreate("CustomerMainStatistics", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return ComputeCustomerMainStatistics();
            })!;

            // Hesaplanan değerleri view'ın okuduğu ViewData'ya aktarıyorum (ViewBag.X ile ViewData["X"] aynı şey)
            foreach (var item in data)
                ViewData[item.Key] = item.Value;

            return View();
        }

        private Dictionary<string, object?> ComputeCustomerMainStatistics()
        {
            var data = new Dictionary<string, object?>();

            var totalCustomerCount = _context.Customers.Count();
            data["TotalCustomerCount"] = totalCustomerCount;

            // Not: int / int bölmesi küsuratı atıyordu (19,9 çıkması gereken yerde 19) ve müşteri yokken sıfıra bölme hatası veriyordu.
            var totalOrderCount = _context.Orders.Count();
            data["AverageOrderPerCustomerCount"] = totalCustomerCount == 0 ? 0 : Math.Round((double)totalOrderCount / totalCustomerCount, 1);

            // Not: Aktif / pasif müşteri sayıları ve kartların altındaki mini grafikler için her müşterinin
            // ilk ve son sipariş tarihini tek sorguda alıyorum. Müşteri başına bir satır geldiği için bellekte tutmak sorun değil.
            var customerDates = _context.Orders
                .GroupBy(o => o.CustomerId)
                .Select(g => new
                {
                    FirstOrderDate = g.Min(o => o.OrderDate),
                    LastOrderDate = g.Max(o => o.OrderDate)
                })
                .ToList();

            var threeMonthsAgo = DateTime.Now.AddMonths(-3);
            var sixMonthsAgo = DateTime.Now.AddMonths(-6);

            data["ActiveCustomerCount"] = customerDates.Count(x => x.LastOrderDate >= threeMonthsAgo);

            // Son 6 ayda sipariş vermeyenler = bütün müşteriler - son 6 ayda en az 1 sipariş verenler
            // (hiç sipariş vermemiş müşteriler de bu sayının içinde)
            data["InactiveCustomerCount"] = totalCustomerCount - customerDates.Count(x => x.LastOrderDate >= sixMonthsAgo);

            #region Mini_Charts

            // Not: Mini grafiklerdeki sayılar [5,6,7,9...] diye elle yazılmış sabit dizilerdi. Son 12 ayın gerçek verisine bağladım.
            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var months = Enumerable.Range(0, 12).Select(i => thisMonth.AddMonths(i - 11)).ToList();
            var firstMonth = months.First();

            var monthlyData = _context.Orders
                .Where(o => o.OrderDate >= firstMonth)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    OrderCount = g.Count(),
                    CustomerCount = g.Select(o => o.CustomerId).Distinct().Count()
                })
                .ToList();

            // 1. kart: o ayın sonuna kadar en az bir sipariş vermiş toplam müşteri (müşteri tabanının büyümesi)
            data["CustomerGrowthSeries"] = months
                .Select(m => customerDates.Count(x => x.FirstOrderDate < m.AddMonths(1)))
                .ToList();

            // 2. kart: o ay sipariş veren müşteri başına düşen sipariş adedi
            data["OrderPerCustomerSeries"] = months
                .Select(m =>
                {
                    var data = monthlyData.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
                    return data == null || data.CustomerCount == 0 ? 0 : Math.Round((double)data.OrderCount / data.CustomerCount, 2);
                })
                .ToList();

            // 3. kart: o ay en az bir sipariş veren müşteri sayısı
            data["ActiveCustomerSeries"] = months
                .Select(m => monthlyData.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.CustomerCount ?? 0)
                .ToList();

            // 4. kart: son siparişini o ay vermiş ve bir daha gelmemiş müşteri sayısı (kayıp müşteriler).
            // Son 6 ay "henüz kayıp sayılmaz" diye pencereyi 6 ay geriye kaydırıyorum.
            data["LostCustomerSeries"] = months
                .Select(m => m.AddMonths(-6))
                .Select(m => customerDates.Count(x => x.LastOrderDate >= m && x.LastOrderDate < m.AddMonths(1)))
                .ToList();

            #endregion

            return data;
        }
    }
}
