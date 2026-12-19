using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.NavbarViewComponents
{
    public class _NavbarQuickMenuComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
