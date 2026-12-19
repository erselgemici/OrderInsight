using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class CategoryController : Controller
    {
        private readonly OrderInsightContext _context;

        public CategoryController(OrderInsightContext context)
        {
            _context = context;
        }

        public IActionResult CategoryList()
        {
            var values = _context.Categories.ToList();
            return View(values);
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            return View();
        }

        [HttpPost]
        public IActionResult CreateCategory(Category category)
        {
            // Not: Boş isimle kategori eklenebiliyordu, basit bir kontrol koydum.
            if (string.IsNullOrWhiteSpace(category.CategoryName))
            {
                ViewBag.Error = "Kategori adı boş bırakılamaz.";
                return View(category);
            }

            _context.Categories.Add(category);
            _context.SaveChanges();
            return RedirectToAction("CategoryList");
        }

        // Not: Silme işlemleri önceden link (GET) ile yapılıyordu. Veri silen bir adresin GET olması sakıncalı:
        // tarayıcı ön yüklemesi ya da başka bir sitedeki bir resim etiketi bile kaydı sildirebilir. Bütün silmeleri POST'a çevirdim,
        // listelerdeki "Sil" butonları artık küçük birer form ve silmeden önce onay soruyor.
        [HttpPost]
        public IActionResult DeleteCategory(int id)
        {
            var value = _context.Categories.Find(id);
            if (value == null)
                return RedirectToAction("CategoryList");

            // Not: Kategori silinince EF ona bağlı ürünleri, ürünler silinince de siparişleri zincirleme siliyor (cascade).
            // Yanlışlıkla bir tıkla binlerce sipariş gitmesin diye, içinde ürün olan kategoriyi sildirmiyorum.
            if (_context.Products.Any(x => x.CategoryId == id))
            {
                TempData["Error"] = $"\"{value.CategoryName}\" kategorisine bağlı ürünler var. Önce ürünleri başka kategoriye taşıyın ya da silin.";
                return RedirectToAction("CategoryList");
            }

            _context.Categories.Remove(value);
            _context.SaveChanges();
            return RedirectToAction("CategoryList");
        }

        [HttpGet]
        public IActionResult UpdateCategory(int id)
        {
            var value = _context.Categories.Find(id);
            if (value == null)
                return RedirectToAction("CategoryList");

            return View(value);
        }

        [HttpPost]
        public IActionResult UpdateCategory(Category category)
        {
            if (string.IsNullOrWhiteSpace(category.CategoryName))
            {
                ViewBag.Error = "Kategori adı boş bırakılamaz.";
                return View(category);
            }

            _context.Categories.Update(category);
            _context.SaveChanges();
            return RedirectToAction("CategoryList");
        }
    }
}
