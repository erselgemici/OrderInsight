using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class ProductController : Controller
    {
        private readonly OrderInsightContext _context;

        public ProductController(OrderInsightContext context)
        {
            _context = context;
        }

        public IActionResult ProductList(int page = 1)
        {
            // Not: Binlerce ürünü tek seferde ToList() ile çekmek yerine sayfalama yapıyorum.
            // Skip/Take SQL tarafında OFFSET-FETCH'e dönüyor, yani veritabanından sadece o sayfanın 12 kaydı geliyor.
            int pageSize = 12; // her sayfada 12 kayıt

            int totalCount = _context.Products.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));

            // Adres çubuğundan page=0 ya da olmayan bir sayfa yazılırsa hata vermesin
            page = Math.Clamp(page, 1, totalPages);

            var values = _context.Products
                                 .OrderBy(p => p.ProductId)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Include(y => y.Category)
                                 .ToList();

            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;

            return View(values);
        }

        // Formlardaki aramalı ürün seçimi buraya istek atıyor (wwwroot/js/entity-picker.js).
        // term: aranan metin, id: seçili kaydın adını getirmek için. En fazla 10 kayıt dönüyor.
        public IActionResult Search(string? term, int? id)
        {
            var query = _context.Products.AsQueryable();

            if (id != null)
                query = query.Where(x => x.ProductId == id);
            else if (!string.IsNullOrWhiteSpace(term))
                query = query.Where(x => x.ProductName.Contains(term.Trim()));
            else
                return Json(Array.Empty<object>());

            var values = query
                .OrderBy(x => x.ProductName)
                .Take(10)
                .Select(x => new { id = x.ProductId, x.ProductName, x.UnitPrice })
                .ToList()
                .Select(x => new { x.id, text = $"{x.ProductName} ({x.UnitPrice:N2} €)" });

            return Json(values);
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateProduct()
        {
            LoadCategoryList();
            return View();
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateProduct(Product Product)
        {
            var error = ValidateProduct(Product);
            if (error != null)
            {
                ViewBag.Error = error;
                LoadCategoryList();
                return View(Product);
            }

            _context.Products.Add(Product);
            _context.SaveChanges();
            return RedirectToAction("ProductList");
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult DeleteProduct(int id)
        {
            var value = _context.Products.Find(id);
            if (value == null)
                return RedirectToAction("ProductList");

            // Not: Siparişi olan ürün silinirse siparişler de siliniyor ve bütün istatistikler değişiyor.
            // O yüzden siparişi olan ürünün silinmesine izin vermiyorum.
            if (_context.Orders.Any(x => x.ProductId == id))
            {
                TempData["Error"] = $"\"{value.ProductName}\" ürününe ait siparişler olduğu için silinemedi.";
                return RedirectToAction("ProductList");
            }

            _context.Products.Remove(value);
            _context.SaveChanges();
            return RedirectToAction("ProductList");
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateProduct(int id)
        {
            var value = _context.Products.Find(id);
            if (value == null)
                return RedirectToAction("ProductList");

            LoadCategoryList();
            return View(value);
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateProduct(Product Product)
        {
            var error = ValidateProduct(Product);
            if (error != null)
            {
                ViewBag.Error = error;
                LoadCategoryList();
                return View(Product);
            }

            _context.Products.Update(Product);
            _context.SaveChanges();
            return RedirectToAction("ProductList");
        }

        // Not: Kategori dropdown'ı hem ekleme hem güncelleme sayfasında lazım, aynı kodu iki kere yazmamak için metoda aldım.
        private void LoadCategoryList()
        {
            ViewBag.CategoryList = _context.Categories
                .Select(x => new SelectListItem
                {
                    Text = x.CategoryName,
                    Value = x.CategoryId.ToString()
                })
                .ToList();
        }

        // Formdan gelen ürünü kontrol eder, sorun varsa hata mesajını döner (sorun yoksa null)
        private string? ValidateProduct(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.ProductName))
                return "Ürün adı boş bırakılamaz.";

            if (!_context.Categories.Any(x => x.CategoryId == product.CategoryId))
                return "Lütfen bir kategori seçin.";

            if (product.UnitPrice < 0 || product.StockQuantity < 0)
                return "Fiyat ve stok negatif olamaz.";

            // Bu alanlar veritabanında boş geçilemiyor, formda boş bırakılırsa kayıt patlamasın
            product.ProductDescription ??= "";
            product.CountryOfOrigin ??= "";
            product.ProductImageUrl ??= "";

            return null;
        }
    }
}
