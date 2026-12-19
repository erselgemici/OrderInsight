using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardMainChartComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _DashboardMainChartComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            #region Main_Statistics

            ViewBag.TodaySales = GetTodaySalesByStatus("Tamamlandı");
            ViewBag.TodaySalesShipped = GetTodaySalesByStatus("Kargoda");
            ViewBag.TodaySalesPreparing = GetTodaySalesByStatus("Hazırlanıyor");

            #endregion

            #region Main_Chart

            // Not: Başlangıç tarihi "bugünden 6 ay önce" alınınca (ör. ayın 19'u) ilk ay yarım kalıyor ve grafikte
            // o ay düşük görünüyordu. Ayın 1'inden başlatıyorum: içinde bulunduğumuz ay + önceki 5 ay = 6 ay.
            var firstMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);

            var monthlySalesRaw = _context.Orders
                .Where(o => o.OrderDate >= firstMonthStart)
                .GroupBy(o => new {
                    o.OrderDate.Year,
                    o.OrderDate.Month,
                    o.OrderStatus
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Durum = g.Key.OrderStatus,
                    SatisAdedi = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToList(); // verileri burada çekiyoruz

            // Formatlama işlemi artık C# tarafında
            // (SQL tarafında string format çevrilemediği için önce ToList, sonra "2026-03" biçimine çeviriyorum)
            var monthlySales = monthlySalesRaw.Select(x => new
            {
                Ay = $"{x.Year}-{x.Month:D2}",
                x.Durum,
                x.SatisAdedi
            }).ToList();

            // ViewBag'e JSON olarak taşı (view tarafında Chart.js bu veriyi okuyor)
            ViewBag.MonthlySalesJson = System.Text.Json.JsonSerializer.Serialize(monthlySales);

            #endregion

            return View();
        }

        // Not: Aynı sorgu üç durum için kopyala-yapıştır yazılmıştı, tek metoda topladım.
        // Bugünkü siparişlerin (adet x birim fiyat) toplamını verilen duruma göre hesaplıyor.
        private double GetTodaySalesByStatus(string status)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var total = _context.Orders
                .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow && o.OrderStatus == status)
                .Join(_context.Products,
                      order => order.ProductId,
                      product => product.ProductId,
                      (order, product) => new { order.Quantity, product.UnitPrice })
                .Sum(x => x.Quantity * x.UnitPrice);

            return Math.Round(total, 2);
        }
    }
}
