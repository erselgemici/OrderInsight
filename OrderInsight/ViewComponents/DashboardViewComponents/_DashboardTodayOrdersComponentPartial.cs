using OrderInsight.Context;
using OrderInsight.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardTodayOrdersComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _DashboardTodayOrdersComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var last5Orders = _context.Orders
                .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new OrderSummaryViewModel
                {
                    OrderId = o.OrderId,
                    ProductName = o.Product.ProductName,
                    CustomerName = o.Customer.CustomerName + " " + o.Customer.CustomerSurname,
                    Quantity = o.Quantity,
                    PaymentMethod = o.PaymentMethod,
                    OrderStatus = o.OrderStatus,
                    UnitPrice = o.Product.UnitPrice
                })
                .ToList();
            return View(last5Orders);
        }
    }
}
