using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsStatisticsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _CustomerAnalyticsStatisticsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Not: Ad-soyada göre gruplanınca adaş müşteriler tek kişi gibi toplanıyordu, CustomerId'ye göre grupluyorum.
            var topCustomerId = _context.Orders.GroupBy(o => o.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.CustomerId).FirstOrDefault();

            ViewBag.TopCustomer = _context.Customers.Where(x => x.CustomerId == topCustomerId)
                .Select(x => x.CustomerName + " " + x.CustomerSurname).FirstOrDefault();

            ViewBag.TopCity = _context.Orders.GroupBy(o => o.Customer.CustomerCity).Select(g => new
            {
                City = g.Key,
                TotalOrders = g.Count()
            }).OrderByDescending(x => x.TotalOrders).Select(x => x.City).FirstOrDefault();

            // DateTime.Now.AddDays(-30) sorgunun içinde yazılınca çevrilirken sorun çıkarabiliyor, dışarıda değişkene aldım
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);
            ViewBag.Last30DaysOrderCount = _context.Orders.Where(o => o.OrderDate >= thirtyDaysAgo).Select(o => o.CustomerId).Distinct().Count();

            ViewBag.TopPaymentMethod = _context.Orders.GroupBy(o => o.PaymentMethod).Select(g => new
            {
                PaymentMethod = g.Key,
                TotalOrders = g.Count(),
            }).OrderByDescending(x => x.TotalOrders).Select(y => y.PaymentMethod).FirstOrDefault();

            return View();
        }
    }
}
