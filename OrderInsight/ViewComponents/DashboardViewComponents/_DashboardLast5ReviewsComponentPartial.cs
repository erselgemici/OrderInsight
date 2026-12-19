using OrderInsight.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardLast5ReviewsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _DashboardLast5ReviewsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            var values = _context.Reviews.OrderByDescending(x => x.ReviewId).Include(y => y.Customer).Include(z => z.Product).Take(5).ToList();
            return View(values);
        }
    }
}
