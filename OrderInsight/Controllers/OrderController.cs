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
        public IActionResult CreateOrder()
        {
            return View();
        }

        [HttpPost]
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
            _context.Orders.Add(order);
            _context.SaveChanges();
            return RedirectToAction("OrderList");
        }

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
        public IActionResult UpdateOrder(int id)
        {
            var value = _context.Orders.Find(id);
            if (value == null)
                return RedirectToAction("OrderList");

            return View(value);
        }

        [HttpPost]
        public IActionResult UpdateOrder(Order order)
        {
            var error = ValidateOrder(order);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(order);
            }

            // Formdaki tarih alanı boş gönderilirse 01.01.0001 kaydedilmesin, eski tarih korunsun
            if (order.OrderDate == default)
            {
                order.OrderDate = _context.Orders
                    .Where(x => x.OrderId == order.OrderId)
                    .Select(x => x.OrderDate)
                    .FirstOrDefault();
            }

            _context.Orders.Update(order);
            _context.SaveChanges();
            return RedirectToAction("OrderList");
        }

        // Not: Formda ürün ve müşteri Id'si elle yazılıyor. Olmayan bir Id yazılınca veritabanı
        // foreign key hatası fırlatıp sayfa patlıyordu, kaydetmeden önce kontrol ediyorum.
        private string? ValidateOrder(Order order)
        {
            if (!_context.Products.Any(x => x.ProductId == order.ProductId))
                return $"{order.ProductId} numaralı bir ürün bulunamadı.";

            if (!_context.Customers.Any(x => x.CustomerId == order.CustomerId))
                return $"{order.CustomerId} numaralı bir müşteri bulunamadı.";

            if (order.Quantity < 1)
                return "Miktar en az 1 olmalı.";

            if (string.IsNullOrWhiteSpace(order.PaymentMethod) || string.IsNullOrWhiteSpace(order.OrderStatus))
                return "Ödeme yöntemi ve sipariş durumu seçilmeli.";

            order.OrderNotes ??= "";
            return null;
        }
    }
}
