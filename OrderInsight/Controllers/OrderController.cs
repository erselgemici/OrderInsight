using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class OrderController : Controller
    {
        private readonly OrderInsightContext _context;

        public OrderController(OrderInsightContext context)
        {
            _context = context;
        }

        public IActionResult OrderList(int page = 1)
        {
            int pageSize = 12; // her sayfada 12 kayıt

            int totalCount = _context.Orders.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            // Not: En yeni sipariş en üstte görünsün diye Id'ye göre tersten sıralıyorum.
            // Include'lar sadece bu sayfadaki 12 sipariş için join yapıyor, yüz binlerce satırın tamamı için değil.
            var values = _context.Orders
                                 .OrderByDescending(p => p.OrderId)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Include(x => x.Product)
                                 .Include(y => y.Customer)
                                 .ToList();

            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;

            return View(values);
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateOrder()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateOrder(Order order)
        {
            var error = ValidateOrder(order);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(order);
            }

            // Not: Önceden sadece tarih kaydediliyordu (saat 00:00). Dashboard'daki "bugünkü son siparişler"
            // sıralaması doğru çalışsın diye saatiyle birlikte kaydediyorum.
            order.OrderDate = DateTime.Now;

            // Sipariş anındaki fiyatı siparişe yazıyorum; ürünün fiyatı sonradan değişse de bu siparişin tutarı değişmeyecek
            order.UnitPrice = _context.Products.Where(x => x.ProductId == order.ProductId).Select(x => x.UnitPrice).First();

            _context.Orders.Add(order);
            _context.SaveChanges();
            return RedirectToAction("OrderList");
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult DeleteOrder(int id)
        {
            var value = _context.Orders.Find(id);
            if (value != null)
            {
                _context.Orders.Remove(value);
                _context.SaveChanges();
            }

            return RedirectToAction("OrderList");
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateOrder(int id)
        {
            var value = _context.Orders.Find(id);
            if (value == null)
                return RedirectToAction("OrderList");

            return View(value);
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateOrder(Order order)
        {
            var error = ValidateOrder(order);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(order);
            }

            // Not: Formda tarih boş gönderilebiliyor, birim fiyat alanı ise hiç yok. Direkt Update dersem tarih 01.01.0001,
            // fiyat 0 olurdu. Eski kaydı okuyup bu iki alanı koruyorum. (AsNoTracking: aşağıda aynı Id ile Update çağıracağım,
            // EF aynı kaydı iki kez takip etmeye çalışıp hata vermesin diye.)
            var existing = _context.Orders.AsNoTracking().FirstOrDefault(x => x.OrderId == order.OrderId);
            if (existing == null)
                return RedirectToAction("OrderList");

            if (order.OrderDate == default)
                order.OrderDate = existing.OrderDate;

            // Ürün değiştirildiyse yeni ürünün güncel fiyatı, değişmediyse sipariş anındaki fiyat kalıyor
            order.UnitPrice = order.ProductId == existing.ProductId
                ? existing.UnitPrice
                : _context.Products.Where(x => x.ProductId == order.ProductId).Select(x => x.UnitPrice).First();

            _context.Orders.Update(order);
            _context.SaveChanges();
            return RedirectToAction("OrderList");
        }

        // Not: Formda ürün ve müşteri Id'si elle yazılıyor. Olmayan bir Id yazılınca veritabanı
        // foreign key hatası fırlatıp sayfa patlıyordu, kaydetmeden önce kontrol ediyorum.
        private string? ValidateOrder(Order order)
        {
            if (!_context.Products.Any(x => x.ProductId == order.ProductId))
                return order.ProductId == 0 ? "Lütfen listeden bir ürün seçin." : $"{order.ProductId} numaralı bir ürün bulunamadı.";

            if (!_context.Customers.Any(x => x.CustomerId == order.CustomerId))
                return order.CustomerId == 0 ? "Lütfen listeden bir müşteri seçin." : $"{order.CustomerId} numaralı bir müşteri bulunamadı.";

            if (order.Quantity < 1)
                return "Miktar en az 1 olmalı.";

            if (string.IsNullOrWhiteSpace(order.PaymentMethod) || string.IsNullOrWhiteSpace(order.OrderStatus))
                return "Ödeme yöntemi ve sipariş durumu seçilmeli.";

            order.OrderNotes ??= "";
            return null;
        }
    }
}
