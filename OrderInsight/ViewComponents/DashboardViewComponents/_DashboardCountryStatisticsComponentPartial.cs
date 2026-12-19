using OrderInsight.Context;
using OrderInsight.Dtos.ChartDtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardCountryStatisticsComponentPartial:ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _DashboardCountryStatisticsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            // Customer tablosuna join'li sorgu
            var data = _context.Orders
                .Where(o => o.Customer.CustomerCountry != null)
                .GroupBy(o => o.Customer.CustomerCountry)
                .Select(g => new CountryOrderDto
                {
                    Country = g.Key,
                    OrderCount = g.Count()
                })
                .OrderByDescending(x => x.OrderCount)
                .Take(5)
                .ToList();

            // Toplam sipariş sayısı (ilk 5 ülkenin toplamı, yüzdeler bu 5 ülke arasındaki paylaşımı gösteriyor)
            var totalOrders = data.Sum(x => x.OrderCount);

            // Yüzde hesapla
            foreach (var item in data)
            {
                item.Percentage = totalOrders == 0 ? 0 : Math.Round((double)item.OrderCount / totalOrders * 100, 1);
            }

            return View(data);
        }
    }
}
