using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
