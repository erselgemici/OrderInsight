using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;
using OrderInsight.Models;
using OrderInsight.Services;

namespace OrderInsight.ViewComponents.CustomerReviewViewComponents
{
    public class _CustomerReviewWithOpenAIAnalysisComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly OpenAIService _openAIService;

        public _CustomerReviewWithOpenAIAnalysisComponentPartial(OrderInsightContext context, OpenAIService openAIService)
        {
            _context = context;
            _openAIService = openAIService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int id)
        {
            ViewBag.CustomerId = id;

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

            // Daha önce üretilmiş analiz varsa onu göster (sipariş analizindeki mantığın aynısı)
            var saved = await _context.CustomerAnalyses
                .Where(x => x.CustomerId == id && x.AnalysisType == AnalysisTypes.Review)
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

            var result = await _openAIService.GetCompletionAsync("You are an expert customer sentiment and behavior analyst.", prompt);

            if (!result.Success)
            {
                ViewBag.AnalysisInfo = result.Error;
                return View();
            }

            // Üretilen analizi veritabanına kaydediyorum, sonraki açılışlarda OpenAI'a gidilmeyecek
            var analysis = new CustomerAnalysis
            {
                CustomerId = id,
                AnalysisType = AnalysisTypes.Review,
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
