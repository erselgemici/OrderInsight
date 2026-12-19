using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.Controllers
{
    public class CustomerAnalyticsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
