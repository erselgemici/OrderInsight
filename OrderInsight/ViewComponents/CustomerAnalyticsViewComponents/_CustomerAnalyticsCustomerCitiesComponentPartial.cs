using OrderInsight.Context;
using OrderInsight.Dtos.ChartDtos;
using OrderInsight.Dtos.CustomerDtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsCustomerCitiesComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _CustomerAnalyticsCustomerCitiesComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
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
            ViewBag.CityLabels = topCities.Select(x => x.CityName).ToList();
            ViewBag.CityValues = topCities.Select(x => x.OrderCount).ToList();

            return View();
        }
    }
}
