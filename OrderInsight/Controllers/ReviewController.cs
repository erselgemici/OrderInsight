using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class ReviewController : Controller
    {
        private readonly OrderInsightContext _context;

        public ReviewController(OrderInsightContext context)
        {
            _context = context;
        }

        public IActionResult ReviewList(int page = 1)
        {
            int pageSize = 12;

            int totalCount = _context.Reviews.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var values = _context.Reviews
                                 .OrderByDescending(p => p.ReviewId)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Include(y => y.Product)
                                 .Include(z => z.Customer)
                                 .ToList();

            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;

            return View(values);
        }

        // Not: Listedeki "Yorumu Gör" butonu yanlışlıkla silme adresine gidiyordu (tıklayınca yorum siliniyordu!).
        // Mesaj listesindeki gibi bir detay metodu yazdım, yorum artık modal içinde açılıyor.
        public IActionResult GetReviewDetail(int id)
        {
            var review = _context.Reviews
                .Include(x => x.Customer)
                .Include(x => x.Product)
                .FirstOrDefault(x => x.ReviewId == id);

            if (review == null)
                return Json(new { success = false });

            return Json(new
            {
                success = true,
                customer = $"{review.Customer.CustomerName} {review.Customer.CustomerSurname}",
                product = review.Product.ProductName,
                rating = review.Rating,
                sentiment = review.Sentiment,
                content = review.ReviewText,
                date = review.ReviewDate.ToString("dd MMM yyyy HH:mm")
            });
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateReview()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateReview(Review review)
        {
            var error = ValidateReview(review);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(review);
            }

            review.ReviewDate = DateTime.Now;
            _context.Reviews.Add(review);
            _context.SaveChanges();
            return RedirectToAction("ReviewList");
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult DeleteReview(int id)
        {
            var value = _context.Reviews.Find(id);
            if (value != null)
            {
                _context.Reviews.Remove(value);
                _context.SaveChanges();
            }

            return RedirectToAction("ReviewList");
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateReview(int id)
        {
            var value = _context.Reviews.Find(id);
            if (value == null)
                return RedirectToAction("ReviewList");

            return View(value);
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateReview(Review review)
        {
            var error = ValidateReview(review);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(review);
            }

            // Not: Güncelleme formunda tarih alanı yok. Direkt Update dersem tarih 01.01.0001 oluyordu,
            // o yüzden eski tarihi veritabanından alıp koruyorum.
            review.ReviewDate = _context.Reviews
                .Where(x => x.ReviewId == review.ReviewId)
                .Select(x => x.ReviewDate)
                .FirstOrDefault();

            _context.Reviews.Update(review);
            _context.SaveChanges();
            return RedirectToAction("ReviewList");
        }

        private string? ValidateReview(Review review)
        {
            if (!_context.Customers.Any(x => x.CustomerId == review.CustomerId))
                return review.CustomerId == 0 ? "Lütfen listeden bir müşteri seçin." : $"{review.CustomerId} numaralı bir müşteri bulunamadı.";

            if (!_context.Products.Any(x => x.ProductId == review.ProductId))
                return review.ProductId == 0 ? "Lütfen listeden bir ürün seçin." : $"{review.ProductId} numaralı bir ürün bulunamadı.";

            if (review.Rating < 1 || review.Rating > 5)
                return "Skor 1 ile 5 arasında olmalı.";

            if (string.IsNullOrWhiteSpace(review.ReviewText))
                return "Değerlendirme metni boş bırakılamaz.";

            review.PurchaseType ??= "";

            // Duygu alanı boş bırakıldıysa puana göre ben dolduruyorum
            if (string.IsNullOrWhiteSpace(review.Sentiment))
                review.Sentiment = review.Rating >= 4 ? "Olumlu" : review.Rating == 3 ? "Nötr" : "Olumsuz";

            return null;
        }
    }
}
