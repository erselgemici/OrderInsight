using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Entities;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    public class CustomerController : Controller
    {
        private readonly OrderInsightContext _context;

        public CustomerController(OrderInsightContext context)
        {
            _context = context;
        }

        public IActionResult CustomerList(string? search, int page = 1)
        {
            int pageSize = 12;

            // Not: 25.000 müşteri içinde birini bulmak için sayfa sayfa gezmek gerekiyordu, arama kutusu ekledim.
            // Sorguyu parça parça kuruyorum (IQueryable): arama varsa Where ekleniyor, veritabanına yine tek sorgu gidiyor.
            var query = _context.Customers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(x =>
                    (x.CustomerName + " " + x.CustomerSurname).Contains(search) ||
                    x.CustomerEmail.Contains(search) ||
                    x.CustomerCity.Contains(search) ||
                    x.CustomerCountry.Contains(search));
            }

            int totalCount = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var values = query
                             .OrderBy(p => p.CustomerId)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .ToList();

            ViewBag.Search = search;
            ViewBag.TotalCount = totalCount;
            ViewBag.Pager = new PagerViewModel
            {
                CurrentPage = page,
                TotalPages = totalPages,
                BaseUrl = string.IsNullOrWhiteSpace(search) ? "/Customer/CustomerList" : $"/Customer/CustomerList?search={Uri.EscapeDataString(search)}"
            };

            return View(values);
        }

        // Formlardaki aramalı müşteri seçimi buraya istek atıyor
        public IActionResult Search(string? term, int? id)
        {
            var query = _context.Customers.AsQueryable();

            if (id != null)
            {
                query = query.Where(x => x.CustomerId == id);
            }
            else if (!string.IsNullOrWhiteSpace(term))
            {
                term = term.Trim();
                query = query.Where(x => (x.CustomerName + " " + x.CustomerSurname).Contains(term) || x.CustomerEmail.Contains(term));
            }
            else
            {
                return Json(Array.Empty<object>());
            }

            var values = query
                .OrderBy(x => x.CustomerName).ThenBy(x => x.CustomerSurname)
                .Take(10)
                .Select(x => new { id = x.CustomerId, text = x.CustomerName + " " + x.CustomerSurname + " - " + x.CustomerCity + " (" + x.CustomerEmail + ")" })
                .ToList();

            return Json(values);
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateCustomer()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateCustomer(Customer Customer)
        {
            var error = ValidateCustomer(Customer);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(Customer);
            }

            _context.Customers.Add(Customer);
            _context.SaveChanges();
            return RedirectToAction("CustomerList");
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult DeleteCustomer(int id)
        {
            var value = _context.Customers.Find(id);
            if (value == null)
                return RedirectToAction("CustomerList");

            // Not: Müşteri silinirse siparişleri, yorumları ve mesajları da zincirleme siliniyor.
            // Siparişi olan müşteriyi sildirmiyorum, yoksa geçmiş satış rakamları değişir.
            if (_context.Orders.Any(x => x.CustomerId == id))
            {
                TempData["Error"] = $"{value.CustomerName} {value.CustomerSurname} adlı müşterinin siparişleri olduğu için silinemedi.";
                return RedirectToAction("CustomerList");
            }

            _context.Customers.Remove(value);
            _context.SaveChanges();
            return RedirectToAction("CustomerList");
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateCustomer(int id)
        {
            var value = _context.Customers.Find(id);
            if (value == null)
                return RedirectToAction("CustomerList");

            return View(value);
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateCustomer(Customer Customer)
        {
            var error = ValidateCustomer(Customer);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(Customer);
            }

            _context.Customers.Update(Customer);
            _context.SaveChanges();
            return RedirectToAction("CustomerList");
        }

        private string? ValidateCustomer(Customer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.CustomerName) || string.IsNullOrWhiteSpace(customer.CustomerSurname))
                return "Müşteri adı ve soyadı boş bırakılamaz.";

            if (string.IsNullOrWhiteSpace(customer.CustomerCountry) || string.IsNullOrWhiteSpace(customer.CustomerCity))
                return "Ülke ve şehir bilgisi boş bırakılamaz (analiz sayfaları bu alanlara göre grupluyor).";

            if (customer.CustomerGender != SeedCatalog.Female && customer.CustomerGender != SeedCatalog.Male)
                return "Lütfen cinsiyet seçin.";

            // Not: Görsel girilmediyse eskiden herkese aynı (erkek) fotoğraf atanıyordu. Artık cinsiyete uygun
            // hazır fotoğraflardan biri seçiliyor; soyadın uzunluğunu sadece fotoğraflar arasında çeşitlilik olsun diye kullanıyorum.
            if (string.IsNullOrWhiteSpace(customer.CustomerImageUrl))
                customer.CustomerImageUrl = SeedCatalog.GetAvatarUrl(customer.CustomerGender, customer.CustomerName.Length + customer.CustomerSurname.Length);

            customer.CustomerEmail ??= "";
            customer.CustomerPhone ??= "";
            customer.CustomerDistrict ??= "";
            customer.CustomerAddress ??= "";

            return null;
        }
    }
}
