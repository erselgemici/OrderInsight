using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    // Not: Açılış sayfası artık Dashboard. Bu controller'da sadece hata sayfası kaldı
    // (Program.cs içindeki UseExceptionHandler("/Home/Error") buraya yönlendiriyor).
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Dashboard");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
