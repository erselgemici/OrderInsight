using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsBlockHeaderComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
