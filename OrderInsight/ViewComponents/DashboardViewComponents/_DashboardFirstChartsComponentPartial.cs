using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Dtos.ChartDtos;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardFirstChartsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _DashboardFirstChartsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Not: Önceden her durum için ayrı Count() sorgusu atılıyordu (5 sorgu). Tek GroupBy ile hepsini bir seferde alıyorum.
            var statusCounts = _context.Orders
                .GroupBy(x => x.OrderStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionary(x => x.Status, x => x.Count);

            var totalOrders = statusCounts.Values.Sum();

            // Not: Kartların altındaki "+2% Artış" gibi yazılar sabit metindi. Gerçek veriden hesaplıyorum:
            // her durumun geçen aydaki payı ile ondan önceki aydaki payı arasındaki fark (yüzde puan olarak).
            // Bilerek içinde bulunduğumuz ayı kullanmıyorum, çünkü son günlerin siparişleri henüz sonuçlanmadığı için
            // "Tamamlandı" oranı her zaman düşmüş gibi görünüyordu.
            var thisMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var lastMonthStart = thisMonthStart.AddMonths(-1);
            var previousMonthStart = thisMonthStart.AddMonths(-2);

            var lastMonth = GetStatusShares(lastMonthStart, thisMonthStart);
            var previousMonth = GetStatusShares(previousMonthStart, lastMonthStart);
            var lastMonthName = lastMonthStart.ToString("MMMM");

            var result = new List<OrderStatusChartDto>
            {
                CreateCard("Hazırlanıyor", "#00BCD4", increaseIsGood: true),
                CreateCard("İptal Edildi", "#FF7043", increaseIsGood: false),
                CreateCard("Kargoda", "#66BB6A", increaseIsGood: true),
                CreateCard("Tamamlandı", "#2196F3", increaseIsGood: true)
            };

            return View(result);

            OrderStatusChartDto CreateCard(string status, string color, bool increaseIsGood)
            {
                statusCounts.TryGetValue(status, out var count);
                lastMonth.TryGetValue(status, out var currentShare);
                previousMonth.TryGetValue(status, out var previousShare);

                var diff = Math.Round(currentShare - previousShare, 1);
                var changeText = diff > 0 ? $"{lastMonthName}: +{diff} puan ⬆" : diff < 0 ? $"{lastMonthName}: {diff} puan ⬇" : $"{lastMonthName}: değişim yok";

                return new OrderStatusChartDto
                {
                    Title = status,
                    Percentage = totalOrders == 0 ? 0 : (int)Math.Round(count * 100.0 / totalOrders),
                    ChangeText = changeText,
                    // İptal oranının artması kötü bir şey, o yüzden onda renk mantığı ters
                    IsPositive = increaseIsGood ? diff >= 0 : diff <= 0,
                    Color = color
                };
            }
        }

        // Verilen tarih aralığında her sipariş durumunun yüzde payını döner
        private Dictionary<string, double> GetStatusShares(DateTime start, DateTime end)
        {
            var counts = _context.Orders
                .Where(x => x.OrderDate >= start && x.OrderDate < end)
                .GroupBy(x => x.OrderStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            double total = counts.Sum(x => x.Count);
            return counts.ToDictionary(x => x.Status, x => total == 0 ? 0 : x.Count * 100.0 / total);
        }
    }
}
