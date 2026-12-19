using OrderInsight.Context;
using OrderInsight.Dtos.ChartDtos;
using OrderInsight.Dtos.CustomerDtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsCustomerCitiesComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IMemoryCache _cache;
        public _CustomerAnalyticsCustomerCitiesComponentPartial(OrderInsightContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IViewComponentResult Invoke()
        {
            // Sonuç 5 dakikalığına bellekte tutuluyor (nedeni StatisticsController.TextualStatistics içindeki notta yazıyor)
            var data = _cache.GetOrCreate("CustomerCities", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return ComputeCustomerCities();
            })!;

            // Hesaplanan değerleri view'ın okuduğu ViewData'ya aktarıyorum (ViewBag.X ile ViewData["X"] aynı şey)
            foreach (var item in data)
                ViewData[item.Key] = item.Value;

            return View();
        }

        private Dictionary<string, object?> ComputeCustomerCities()
        {
            var data = new Dictionary<string, object?>();

            var topCities = _context.Orders
                   .Where(o => o.Customer.CustomerCity != null)
                   .GroupBy(o => o.Customer.CustomerCity)
                   .Select(g => new
                   {
                       CityName = g.Key,
                       OrderCount = g.Count()
                   })
                   .OrderByDescending(x => x.OrderCount)
                   .Take(7)
                   .ToList();

            // Chart.js'e göndermek için ViewBag veya ViewModel kullanılabilir
            data["CityLabels"] = topCities.Select(x => x.CityName).ToList();
            data["CityValues"] = topCities.Select(x => x.OrderCount).ToList();

            return data;
        }
    }
}
