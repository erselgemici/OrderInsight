using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.AdminLayoutViewComponents
{
    public class _AdminLayotuNavbarComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
