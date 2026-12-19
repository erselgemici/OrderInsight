using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.Controllers
{
    public class CustomerReviewController : Controller
    {
        private readonly OrderInsightContext _context;

        public CustomerReviewController(OrderInsightContext context)
        {
            _context = context;
        }

        // Not: Burada da müşteri sabitti (id = 657). Adresten gelen id'ye göre çalışacak şekilde değiştirdim.
        public IActionResult CustomerReviewWithOpenAI(int id)
        {
            // id verilmediyse en son değerlendirme yazan müşteriyi açıyorum
            if (id == 0)
            {
                id = _context.Reviews.OrderByDescending(x => x.ReviewId).Select(x => x.CustomerId).FirstOrDefault();
            }

            if (!_context.Customers.Any(x => x.CustomerId == id))
            {
                TempData["Error"] = "Analiz edilecek müşteri bulunamadı.";
                return RedirectToAction("CustomerList", "Customer");
            }

            ViewBag.CustomerId = id;
            return View();
        }
    }
}
