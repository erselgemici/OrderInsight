using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerDetailViewComponents
{
    public class _CustomerDetailStatisticsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _CustomerDetailStatisticsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke(int id)
        {
            ViewBag.TotalOrderCount = _context.Orders.Where(x => x.CustomerId == id).Count();
            ViewBag.CompletedOrderCount = _context.Orders.Where(x => x.CustomerId == id && x.OrderStatus == "Tamamlandı").Count();
            ViewBag.CanceledOrderCount = _context.Orders.Where(x => x.CustomerId == id && x.OrderStatus == "İptal Edildi").Count();
            ViewBag.GetCustomerCountry = _context.Customers.Where(x => x.CustomerId == id).Select(y => y.CustomerCountry).FirstOrDefault();
            ViewBag.GetCustomerCity = _context.Customers.Where(x => x.CustomerId == id).Select(y => y.CustomerCity).FirstOrDefault();

            // Not: Şehir ve toplam harcama view tarafında sabit yazılmıştı ("İstanbul" ve "48747.67 €").
            // Şehri yukarıdaki ViewBag'den, harcamayı da iptal edilmeyen siparişlerin (adet x sipariş anındaki birim fiyat) toplamından alıyorum.
            var totalSpent = _context.Orders
                .Where(x => x.CustomerId == id && x.OrderStatus != "İptal Edildi")
                .Sum(x => x.Quantity * x.UnitPrice);

            ViewBag.TotalSpentMoney = Math.Round(totalSpent, 2);

            return View();
        }
    }
}
