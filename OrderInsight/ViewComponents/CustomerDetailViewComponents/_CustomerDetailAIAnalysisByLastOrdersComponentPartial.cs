using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;
using OrderInsight.Models;
using OrderInsight.Services;

namespace OrderInsight.ViewComponents.CustomerDetailViewComponents
{
    public class _CustomerDetailAIAnalysisByLastOrdersComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly OpenAIService _openAIService;

        public _CustomerDetailAIAnalysisByLastOrdersComponentPartial(OrderInsightContext context, OpenAIService openAIService)
        {
            _context = context;
            _openAIService = openAIService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int id)
        {
            ViewBag.CustomerId = id;

            //Müşteri Bilgisi
            var customer = _context.Customers
                .Where(c => c.CustomerId == id)
                .Select(c => new { c.CustomerName, c.CustomerSurname })
                .FirstOrDefault();

            //Müşterinin Son 20 Siparişi
            // Not: Aynı listeyi sayfanın altındaki tabloda da gösteriyorum (yapay zekaya hangi verinin gittiği ekranda görünsün diye).
            var orders = _context.Orders
                .Where(o => o.CustomerId == id)
                .OrderByDescending(o => o.OrderDate)
                .Take(20)
                .Select(o => new CustomerLastOrderViewModel
                {
                    OrderDate = o.OrderDate,
                    Product = o.Product.ProductName,
                    Category = o.Product.Category.CategoryName,
                    Quantity = o.Quantity,
                    UnitPrice = o.UnitPrice,
                    TotalPrice = o.Quantity * o.UnitPrice
                })
                .ToList();

            ViewBag.LastOrders = orders;

            if (customer == null || orders.Count == 0)
            {
                ViewBag.AnalysisInfo = "Bu müşterinin henüz siparişi olmadığı için analiz yapılamadı.";
                return View();
            }

            // Not: Önce veritabanına bakıyorum. Bu müşteri için daha önce analiz üretildiyse OpenAI'a tekrar istek atmıyorum.
            // Kullanıcı "Analizi Yenile" derse kayıt siliniyor (CustomerDetailController.RefreshAnalysis) ve burası yeniden üretiyor.
            var saved = await _context.CustomerAnalyses
                .Where(x => x.CustomerId == id && x.AnalysisType == AnalysisTypes.Order)
                .OrderByDescending(x => x.CustomerAnalysisId)
                .FirstOrDefaultAsync();

            if (saved != null)
            {
                ShowAnalysis(saved);
                return View();
            }

            // Not: Her analiz üretimi ücretli bir OpenAI isteği. İzleyici rolündeki kullanıcı kayıtlı analizi görebiliyor
            // ama yenisini üretemiyor; yoksa sadece sayfaları gezerek yüzlerce istek attırabilirdi.
            if (!UserClaimsPrincipal.IsInRole(AppRoles.Admin))
            {
                ViewBag.AnalysisInfo = "Bu müşteri için henüz analiz üretilmemiş. Analizi yönetici rolündeki bir kullanıcı bu sayfayı açarak üretebilir.";
                return View();
            }

            // Türkçe karakterler \u015F gibi kaçış kodlarına dönüşmesin, veri olduğu gibi gitsin
            var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
            var jsonData = JsonSerializer.Serialize(new { customer.CustomerName, customer.CustomerSurname, Orders = orders }, jsonOptions);

            //Prompt Yazımı
            // Not: Cevabı <h4> başlıklarıyla istememizin sebebi, metni bu başlıklardan bölüp 6 ayrı karta dağıtmak.
            string prompt = $@"
⚠️ Çok önemli:
Kesinlikle ``` (backtick) veya kod bloğu verme.
Sadece saf HTML üret. Markdown verme. Kod bloğu verme.

Sen bir veri analisti ve müşteri davranış uzmanısın.
Aşağıdaki veriyi analiz et ve sonucu HTML formatında ver.

Bu başlıkları kullan (sırasını ve isimleri değiştirme):

<h4>👤 Müşteri Profili</h4>
<p><b>Ad:</b> ...</p>
<p><b>Soyad:</b> ...</p>
<p><b>Toplam Sipariş:</b> ...</p>
<p><b>Toplam Harcama:</b> ...</p>

<h4>🛍️ Ürün Tercihleri</h4>
<ul>
  <li>🏠 Ev & Dekorasyon – X sipariş</li>
  <li>💄 Kozmetik – X sipariş</li>
</ul>
<p><b>Öne çıkan ürünler:</b></p>
<ul>
  <li>Ürün adı (adet — fiyat)</li>
</ul>

<h4>⏰ Zaman Bazlı Alışveriş Davranışı</h4>
<p>En yoğun ay: ...</p>
<p>En yoğun gün: ...</p>
<p>Favori saat aralığı: ...</p>

<h4>💰 Ortalama Harcama ve Sıklık</h4>
<p>Aylık ortalama sipariş: ...</p>
<p>Ortalama sepet tutarı: ...</p>
<p>En yüksek sipariş: ...</p>
<p>En düşük sipariş: ...</p>

<h4>🎯 Sadakat ve Tekrar Harcama Eğilimi</h4>
<p>Tekrar alışveriş eğilimi: ...</p>
<p>Marka sadakati: ...</p>
<p>Kategori sadakati: ...</p>

<h4>🚀 Pazarlama Önerileri</h4>
<ul>
  <li>🎁 Kampanya önerisi: ...</li>
  <li>✉️ Hedefli e-posta: ...</li>
  <li>🆕 Yeni ürün tanıtımı önerisi: ...</li>
</ul>

Veri:
{jsonData}
";

            var result = await _openAIService.GetCompletionAsync("You are a senior marketing data analyst.", prompt);

            if (!result.Success)
            {
                ViewBag.AnalysisInfo = result.Error;
                return View();
            }

            // Üretilen analizi veritabanına kaydediyorum, sonraki açılışlarda OpenAI'a gidilmeyecek
            var analysis = new CustomerAnalysis
            {
                CustomerId = id,
                AnalysisType = AnalysisTypes.Order,
                Content = result.Content,
                CreatedDate = DateTime.Now
            };
            _context.CustomerAnalyses.Add(analysis);
            await _context.SaveChangesAsync();

            ShowAnalysis(analysis);
            return View();
        }

        // Cevabı <h4> başlıklarından bölüp her bölümü ayrı bir karta veriyorum (ilk parça boş geliyor, o yüzden 1'den başlıyor)
        private void ShowAnalysis(CustomerAnalysis analysis)
        {
            string[] sections = analysis.Content.Split("<h4>");
            ViewBag.AnalysisSection1 = "<h4>" + sections.ElementAtOrDefault(1);
            ViewBag.AnalysisSection2 = "<h4>" + sections.ElementAtOrDefault(2);
            ViewBag.AnalysisSection3 = "<h4>" + sections.ElementAtOrDefault(3);
            ViewBag.AnalysisSection4 = "<h4>" + sections.ElementAtOrDefault(4);
            ViewBag.AnalysisSection5 = "<h4>" + sections.ElementAtOrDefault(5);
            ViewBag.AnalysisSection6 = "<h4>" + sections.ElementAtOrDefault(6);
            ViewBag.AnalysisDate = analysis.CreatedDate;
        }
    }
}
