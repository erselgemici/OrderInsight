using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardKpiComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _DashboardKpiComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            #region Kpi_1

            var now = DateTime.Now;
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var yesterday = today.AddDays(-1);

            // Not: Burada x.OrderDate == today yazıyordu. Bu sadece saati tam 00:00:00 olan siparişleri sayar,
            // saat bilgisi olan siparişler hiç sayılmaz. Gün başı - gün sonu aralığı vererek düzelttim.
            var todayOrderCount = _context.Orders.Where(x => x.OrderDate >= today && x.OrderDate < tomorrow).Count();

            // Not: Günün ortasında "bugün" ile "dünün tamamı"nı kıyaslamak haksızlık olur, değişim hep eksi çıkar.
            // Dünün de aynı saate kadar olan kısmını alıyorum.
            var yesterdaySameTime = now.AddDays(-1);
            var yesterdayOrderCount = _context.Orders.Where(x => x.OrderDate >= yesterday && x.OrderDate < yesterdaySameTime).Count();

            if (todayOrderCount > yesterdayOrderCount)
            {
                ViewBag.TrendingIcon = "zmdi zmdi-trending-up float-right";
            }
            else
            {
                ViewBag.TrendingIcon = "zmdi zmdi-trending-down float-right";
            }

            // Not: Dün hiç sipariş yoksa sıfıra bölme hatası (DivideByZeroException) fırlıyor ve bütün dashboard açılmıyordu.
            // Aşağıdaki bölmelerin hepsine sıfır kontrolü ekledim.
            decimal changeRate = 0;
            if (yesterdayOrderCount > 0)
                changeRate = ((decimal)(todayOrderCount - yesterdayOrderCount) / yesterdayOrderCount) * 100;

            if (changeRate < 0)
            {
                ViewBag.ChangeRateColor = "red";
            }
            else
            {
                ViewBag.ChangeRateColor = "green";
            }

            // Not: Günlük ortalama için bütün siparişler güne göre gruplanıyordu (GroupBy + Average), bu tüm tabloyu taramak demek.
            // Toplam sipariş sayısını ilk ve son sipariş arasındaki gün sayısına bölmek aynı sonucu veriyor.
            var totalOrders = _context.Orders.Count();
            double dailyAverageOrders = 0;
            if (totalOrders > 0)
            {
                var firstOrderDate = _context.Orders.Min(x => x.OrderDate);
                var lastOrderDate = _context.Orders.Max(x => x.OrderDate);
                var dayCount = (lastOrderDate.Date - firstOrderDate.Date).Days + 1;
                dailyAverageOrders = (double)totalOrders / dayCount;
            }

            double ratio = dailyAverageOrders > 0 ? (todayOrderCount / dailyAverageOrders) * 100.0 : 0;

            // Progress bar'ın genişliği olarak kullanılıyor, %100'ü geçerse taşmasın
            ViewBag.TodayVsAverageRatio = Math.Min(100, Math.Round(ratio, 2));
            ViewBag.TodayOrderCount = todayOrderCount;
            ViewBag.DailyOrderChange = Math.Round(changeRate, 2);

            #endregion

            #region Kpi_2

            var sevenDaysAgo = today.AddDays(-7);

            var totalOrders7Days = _context.Orders.Count(x => x.OrderDate >= sevenDaysAgo && x.OrderDate < tomorrow);
            var cancelledOrders7Days = _context.Orders.Count(x => x.OrderStatus == "İptal Edildi" && x.OrderDate >= sevenDaysAgo && x.OrderDate < tomorrow);

            decimal cancelRate = 0;
            if (totalOrders7Days > 0)
                cancelRate = ((decimal)cancelledOrders7Days / totalOrders7Days) * 100;

            ViewBag.CancelledOrders7Days = cancelledOrders7Days;
            ViewBag.CancelRate = Math.Round(cancelRate, 2);
            ViewBag.CancelColor = "red";
            ViewBag.CancelText = cancelRate > 5 ? "Yüksek İptal Oranı ⚠️" : "Normal Düzeyde";

            #endregion

            #region Kpi_3

            var completedOrders = _context.Orders.Count(x => x.OrderStatus == "Tamamlandı");

            decimal completionRate = 0;
            if (totalOrders > 0)
                completionRate = ((decimal)completedOrders / totalOrders) * 100;

            ViewBag.CompletionRate = Math.Round(completionRate, 2);
            ViewBag.CompletedOrders = completedOrders;
            ViewBag.CompletionText = completionRate >= 80 ? "Mükemmel Performans 💪" : "İyileşme Devam Ediyor 📈";

            #endregion

            return View();
        }
    }
}
