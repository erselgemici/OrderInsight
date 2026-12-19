using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class CustomerDetailController : Controller
    {
        private readonly OrderInsightContext _context;

        public CustomerDetailController(OrderInsightContext context)
        {
            _context = context;
        }

        // Not: Bu sayfa hep 8 numaralı müşteriyi gösteriyordu (component'lerin içinde id = 8 diye sabitlenmişti).
        // Artık adresten gelen id'ye göre çalışıyor: /CustomerDetail/Index/125 gibi. Müşteri listesindeki "Analiz" butonu buraya geliyor.
        public IActionResult Index(int id)
        {
            // Menüden id'siz gelinirse en son sipariş veren müşteriyi açıyorum, boş sayfa görünmesin
            if (id == 0)
            {
                id = _context.Orders.OrderByDescending(x => x.OrderId).Select(x => x.CustomerId).FirstOrDefault();
            }

            if (!_context.Customers.Any(x => x.CustomerId == id))
            {
                TempData["Error"] = "Analiz edilecek müşteri bulunamadı.";
                return RedirectToAction("CustomerList", "Customer");
            }

            ViewBag.CustomerId = id;
            return View();
        }

        // Not: Kayıtlı analizi siler; sayfa yeniden açılınca component analizi OpenAI'dan baştan üretir.
        // type: "Order" (sipariş analizi) ya da "Review" (yorum analizi)
        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult RefreshAnalysis(int id, string type)
        {
            var analyses = _context.CustomerAnalyses.Where(x => x.CustomerId == id && x.AnalysisType == type).ToList();
            _context.CustomerAnalyses.RemoveRange(analyses);
            _context.SaveChanges();

            if (type == AnalysisTypes.Review)
                return RedirectToAction("CustomerReviewWithOpenAI", "CustomerReview", new { id });

            return RedirectToAction("Index", new { id });
        }
    }
}
