using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Models;

namespace OrderInsight.ViewComponents.NavbarViewComponents
{
    public class _NavbarNotificationsComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _NavbarNotificationsComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Not: Bildirim listesi şablondan kalma İngilizce sabit yazılardı ("12 new members joined" gibi).
            // Veritabanından gerçek bilgileri gösterecek şekilde değiştirdim. Bu component her sayfada çalıştığı için
            // sorguları bilerek hafif tuttum (tarih index'i kullanan sayımlar ve tek kayıt çeken sorgular).
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var items = new List<NavbarItemViewModel>();

            var todayOrderCount = _context.Orders.Count(x => x.OrderDate >= today && x.OrderDate < tomorrow);
            items.Add(new NavbarItemViewModel
            {
                Title = $"Bugün {todayOrderCount} sipariş geldi",
                Description = "Sipariş listesine git",
                Icon = "add_shopping_cart",
                CssClass = "l-turquoise",
                Url = "/Order/OrderList/"
            });

            var weekAgo = today.AddDays(-7);
            var waitingCount = _context.Orders.Count(x => x.OrderDate >= weekAgo && x.OrderStatus == "Beklemede");
            items.Add(new NavbarItemViewModel
            {
                Title = $"{waitingCount} sipariş beklemede",
                Description = "Son 7 gün",
                Icon = "hourglass_empty",
                CssClass = "l-amber",
                Url = "/Order/OrderList/"
            });

            var lowStockCount = _context.Products.Count(x => x.StockQuantity <= 9);
            items.Add(new NavbarItemViewModel
            {
                Title = $"{lowStockCount} ürünün stoğu kritik",
                Description = "Stok adedi 9 ve altı",
                Icon = "warning",
                CssClass = "l-coral",
                Url = "/Product/ProductList/"
            });

            var lastMessage = _context.Messages
                .OrderByDescending(x => x.MessageId)
                .Select(x => new { x.MessageSubject, x.CreatedDate, Sender = x.Customer.CustomerName + " " + x.Customer.CustomerSurname })
                .FirstOrDefault();

            if (lastMessage != null)
            {
                items.Add(new NavbarItemViewModel
                {
                    Title = $"{lastMessage.Sender}: {lastMessage.MessageSubject}",
                    Description = TimeAgo(lastMessage.CreatedDate),
                    Icon = "mail",
                    CssClass = "l-blue",
                    Url = "/Message/MessageList/"
                });
            }

            var lastReview = _context.Reviews
                .OrderByDescending(x => x.ReviewId)
                .Select(x => new { x.Rating, x.ReviewDate, x.Product.ProductName })
                .FirstOrDefault();

            if (lastReview != null)
            {
                items.Add(new NavbarItemViewModel
                {
                    Title = $"{lastReview.ProductName} ürününe {lastReview.Rating} puan verildi",
                    Description = TimeAgo(lastReview.ReviewDate),
                    Icon = "comment",
                    CssClass = "l-seagreen",
                    Url = "/Review/ReviewList/"
                });
            }

            return View(items);
        }

        // Tarihi "5 dakika önce", "3 saat önce" gibi yazıya çevirir
        private static string TimeAgo(DateTime date)
        {
            var diff = DateTime.Now - date;

            if (diff.TotalMinutes < 1) return "Az önce";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} dakika önce";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} saat önce";
            if (diff.TotalDays < 30) return $"{(int)diff.TotalDays} gün önce";

            return date.ToString("dd MMM yyyy");
        }
    }
}
