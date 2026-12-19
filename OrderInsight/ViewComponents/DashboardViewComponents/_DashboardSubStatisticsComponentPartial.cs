using OrderInsight.Context;
using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardSubStatisticsComponentPartial:ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _DashboardSubStatisticsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            ViewBag.CategoryCount = _context.Categories.Count();
            ViewBag.ProductCount = _context.Products.Count();
            ViewBag.CustomerCount = _context.Customers.Count();
            ViewBag.OrderCount = _context.Orders.Count();
            ViewBag.CountryCount = _context.Customers.Select(x=>x.CustomerCountry).Distinct().Count();
            ViewBag.CityCount = _context.Customers.Select(x=>x.CustomerCity).Distinct().Count();

            return View();
        }
    }
}
