using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardBlockHeaderComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
