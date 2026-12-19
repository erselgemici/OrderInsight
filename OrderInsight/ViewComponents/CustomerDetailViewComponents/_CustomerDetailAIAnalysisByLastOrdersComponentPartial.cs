using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;
using OrderInsight.Models;

namespace OrderInsight.ViewComponents.CustomerDetailViewComponents
{
    public class _CustomerDetailAIAnalysisByLastOrdersComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public _CustomerDetailAIAnalysisByLastOrdersComponentPartial(OrderInsightContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<IViewComponentResult> InvokeAsync(int id)
        {
            //Müşteri Bilgisi
            var customer = _context.Customers
                .Where(c => c.CustomerId == id)
                .Select(c => new { c.CustomerName, c.CustomerSurname })
                .FirstOrDefault();

            //Müşterinin Son 20 Siparişi
            // Not: Müşteri ve siparişleri tek sorguda iç içe Select ile çekiliyordu. Ayrı sorguya aldım,
            // hem daha okunaklı hem de aynı listeyi sayfanın altındaki tabloda da gösteriyorum
            // (yapay zekaya hangi verinin gittiği ekranda görünsün diye).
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
                    UnitPrice = o.Product.UnitPrice,
                    TotalPrice = o.Quantity * o.Product.UnitPrice
                })
                .ToList();

            ViewBag.LastOrders = orders;

            if (customer == null || orders.Count == 0)
            {
                ViewBag.AnalysisInfo = "Bu müşterinin henüz siparişi olmadığı için analiz yapılamadı.";
                return View();
            }

            // Not: Api anahtarı kodun içinde düz metin olarak duruyordu. User Secrets'a taşıdım (OpenAI:ApiKey).
            // Anahtar tanımlı değilse OpenAI'a hiç istek atmıyorum, sayfada bilgilendirme mesajı çıkıyor.
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                ViewBag.AnalysisInfo = "Yapay zeka analizi için OpenAI anahtarı tanımlı değil. Anahtarı User Secrets'a \"OpenAI:ApiKey\" adıyla ekledikten sonra bu alanda müşterinin alışveriş analizi görünecek.";
                return View();
            }

            // Türkçe karakterler \u015F gibi kaçış kodlarına dönüşmesin, veri olduğu gibi gitsin
            var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
            var jsonData = JsonSerializer.Serialize(new { customer.CustomerName, customer.CustomerSurname, Orders = orders }, jsonOptions);

            //Prompt Yazımı
            // Not: Cevabı <h4> başlıklarıyla istememizin sebebi, aşağıda metni bu başlıklardan bölüp 6 ayrı karta dağıtmak.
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

            //OpenAI Api İsteği
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(60);
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var requestBody = new
            {
                model = _configuration["OpenAI:Model"] ?? "gpt-4o-mini",
                messages = new[]
                {
                    new {role="system",content="You are a senior marketing data analyst."},
                    new {role="user",content=prompt},
                },
                temperature = 0.5
            };

            var jsonRequest = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            try
            {
                //İsteği Gönderme
                var response = await httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
                var responseString = await response.Content.ReadAsStringAsync();

                // Not: Anahtar yanlışsa ya da kota bittiyse cevapta "choices" alanı olmuyor ve eski kod burada patlıyordu.
                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.AnalysisInfo = $"OpenAI servisi hata döndü ({(int)response.StatusCode}). Api anahtarını ve kullanım kotasını kontrol edin.";
                    return View();
                }

                //Json Cevabı Ayrıştır
                var doc = JsonDocument.Parse(responseString);
                var completion = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "";

                // Cevabı <h4> başlıklarından bölüp her bölümü ayrı bir karta veriyorum (ilk parça boş geliyor, o yüzden 1'den başlıyor)
                string[] sections = completion.Split("<h4>");
                ViewBag.AnalysisSection1 = "<h4>" + sections.ElementAtOrDefault(1);
                ViewBag.AnalysisSection2 = "<h4>" + sections.ElementAtOrDefault(2);
                ViewBag.AnalysisSection3 = "<h4>" + sections.ElementAtOrDefault(3);
                ViewBag.AnalysisSection4 = "<h4>" + sections.ElementAtOrDefault(4);
                ViewBag.AnalysisSection5 = "<h4>" + sections.ElementAtOrDefault(5);
                ViewBag.AnalysisSection6 = "<h4>" + sections.ElementAtOrDefault(6);
            }
            catch (Exception)
            {
                // İnternet yoksa ya da istek zaman aşımına uğradıysa sayfanın geri kalanı yine açılsın
                ViewBag.AnalysisInfo = "OpenAI servisine ulaşılamadı. İnternet bağlantısını kontrol edip sayfayı yenileyin.";
            }

            return View();
        }
    }
}
