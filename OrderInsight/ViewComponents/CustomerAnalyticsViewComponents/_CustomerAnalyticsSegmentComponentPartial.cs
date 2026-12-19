using OrderInsight.Context;
using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsSegmentComponentPartial:ViewComponent
    {
        private readonly OrderInsightContext _context;
        public _CustomerAnalyticsSegmentComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
