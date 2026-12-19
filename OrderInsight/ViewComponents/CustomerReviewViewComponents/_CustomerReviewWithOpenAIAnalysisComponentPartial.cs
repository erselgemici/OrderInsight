using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerReviewViewComponents
{
    public class _CustomerReviewWithOpenAIAnalysisComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public _CustomerReviewWithOpenAIAnalysisComponentPartial(OrderInsightContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<IViewComponentResult> InvokeAsync(int id)
        {
            // Müşterinin son 10 yorumu (ürün adıyla birlikte, sayfanın altındaki tabloda da gösteriliyor)
            var reviews = await _context.Reviews
                .Where(r => r.CustomerId == id)
                .OrderByDescending(r => r.ReviewDate)
                .Take(10)
                .Include(r => r.Product)
                .ToListAsync();

            ViewBag.LastReviews = reviews;

            if (!reviews.Any())
            {
                ViewBag.AnalysisInfo = "Bu müşterinin henüz değerlendirmesi olmadığı için analiz yapılamadı.";
                return View();
            }

            // Not: Api anahtarı User Secrets'tan okunuyor (OpenAI:ApiKey). Yoksa istek atılmıyor, bilgilendirme mesajı gösteriliyor.
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                ViewBag.AnalysisInfo = "Yapay zeka analizi için OpenAI anahtarı tanımlı değil. Anahtarı User Secrets'a \"OpenAI:ApiKey\" adıyla ekledikten sonra bu alanda müşterinin yorum analizi görünecek.";
                return View();
            }

            // Modele sadece analiz için gereken alanları gönderiyorum (müşterinin kişisel bilgileri gitmiyor)
            var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
            var jsonData = JsonSerializer.Serialize(reviews.Select(r => new
            {
                r.Rating,
                r.Sentiment,
                r.ReviewText,
                r.ReviewDate
            }), jsonOptions);

            string prompt = $@"
⚠️ Sadece saf HTML üret. Kod bloğu üretme. Markdown verme.

Sen bir müşteri davranış analisti + psikoloji destekli yorum analiz uzmanısın.
Aşağıdaki müşteriye ait son yorumları analiz et ve HTML oluştur.

Kullanacağın başlıklar ve format:

<h4>👤 Müşteri Yorum Profili</h4>
<p><b>Genel tutum:</b> ...</p>
<p><b>Yorum tarzı:</b> ...</p>
<p><b>Ortalama Rating:</b> ...</p>

<h4>📊 Duygu & Ton Analizi</h4>
<p><b>Olumlu:</b> ...</p>
<p><b>Olumsuz:</b> ...</p>
<p><b>Nötr:</b> ...</p>
<p><b>Dil ve ton:</b> ...</p>

<h4>🧠 Karakter Analizi (Review Temelli)</h4>
<ul>
<li>Memnuniyet eşiği: ...</li>
<li>Şikayet hassasiyeti: ...</li>
<li>Beklenti seviyesi: ...</li>
<li>Kişilik tipi: ...</li>
</ul>

<h4>🔥 Şikayet & Övgü Temaları</h4>
<p><b>Şikayet ettiği konular:</b></p>
<ul><li>...</li></ul>
<p><b>Övdüğü konular:</b></p>
<ul><li>...</li></ul>

<h4>📈 Davranış Trendi</h4>
<p><b>Duygu değişimi:</b> ...</p>
<p><b>Memnuniyet eğilim:</b> ...</p>
<p><b>Risk analizi:</b> ...</p>

<h4>🚀 Aksiyon & İletişim Stratejisi</h4>
<ul>
<li>Müşteriye yaklaşım:</li>
<li>Destek iletişim dili:</li>
<li>Müşteri bağlılığını artırma önerisi:</li>
</ul>

Veri: {jsonData}
";

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(60);
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var requestBody = new
            {
                model = _configuration["OpenAI:Model"] ?? "gpt-4o-mini",
                messages = new[]
                {
                    new { role = "system", content = "You are an expert customer sentiment and behavior analyst." },
                    new { role = "user", content = prompt }
                },
                temperature = 0.5
            };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            try
            {
                var response = await httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.AnalysisInfo = $"OpenAI servisi hata döndü ({(int)response.StatusCode}). Api anahtarını ve kullanım kotasını kontrol edin.";
                    return View();
                }

                var doc = JsonDocument.Parse(responseString);
                var completion = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";

                // Cevap <h4> başlıklarından bölünüp 6 karta dağıtılıyor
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
                ViewBag.AnalysisInfo = "OpenAI servisine ulaşılamadı. İnternet bağlantısını kontrol edip sayfayı yenileyin.";
            }

            return View();
        }
    }
}
