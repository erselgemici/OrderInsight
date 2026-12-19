using OrderInsight.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardLowStockProductsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _DashboardLowStockProductsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            // Not: Sıralama olmadan Take(15) denince veritabanı rastgele 15 ürün dönüyordu. Stoğu en az olan en üstte gelsin diye sıraladım.
            var values = _context.Products.Include(x => x.Category).Where(y => y.StockQuantity <= 9).OrderBy(y => y.StockQuantity).Take(15).ToList();
            return View(values);
        }
    }
}
