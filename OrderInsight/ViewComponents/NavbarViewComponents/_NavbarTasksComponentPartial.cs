using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Models;

namespace OrderInsight.ViewComponents.NavbarViewComponents
{
    public class _NavbarTasksComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _NavbarTasksComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Not: Burada şablonun örnek görevleri vardı ("Footer display issue %72" gibi).
            // Yerine son 7 günün siparişlerinin durumlara göre dağılımını gösteriyorum.
            var weekAgo = DateTime.Today.AddDays(-7);

            var statusCounts = _context.Orders
                .Where(x => x.OrderDate >= weekAgo)
                .GroupBy(x => x.OrderStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            double total = statusCounts.Sum(x => x.Count);

            // Durumlara göre progress bar renkleri
            var colors = new Dictionary<string, string>
            {
                { "Tamamlandı", "progress-bar-success" },
                { "Kargoda", "progress-bar-info" },
                { "Hazırlanıyor", "progress-bar-warning" },
                { "Beklemede", "progress-bar-striped" },
                { "İptal Edildi", "progress-bar-danger" }
            };

            var items = statusCounts
                .OrderByDescending(x => x.Count)
                .Select(x => new NavbarItemViewModel
                {
                    Title = x.Status,
                    Description = $"{x.Count} sipariş",
                    Percentage = total == 0 ? 0 : (int)Math.Round(x.Count * 100.0 / total),
                    CssClass = colors.ContainsKey(x.Status) ? colors[x.Status] : "progress-bar-striped"
                })
                .ToList();

            return View(items);
        }
    }
}
