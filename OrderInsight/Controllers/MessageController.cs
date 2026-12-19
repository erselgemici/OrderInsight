using Microsoft.AspNetCore.Authorization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class MessageController : Controller
    {
        private readonly OrderInsightContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public MessageController(OrderInsightContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public IActionResult MessageList(int page = 1)
        {
            int pageSize = 12; // her sayfada 12 kayıt

            int totalCount = _context.Messages.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var values = _context.Messages
                                 .OrderByDescending(p => p.MessageId)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Include(y => y.Customer)
                                 .ToList();

            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;

            return View(values);
        }

        // Listedeki "Mesajı Aç" butonu buraya ajax isteği atıyor, dönen json modal içinde gösteriliyor
        public IActionResult GetMessageDetail(int id)
        {
            var message = _context.Messages
                .Include(x => x.Customer)
                .FirstOrDefault(x => x.MessageId == id);

            if (message == null)
                return Json(new { success = false });

            return Json(new
            {
                success = true,
                messageId = message.MessageId,
                sender = $"{message.Customer.CustomerName} {message.Customer.CustomerSurname}",
                subject = message.MessageSubject,
                content = message.MessageText,
                date = message.CreatedDate.ToString("dd MMM yyyy HH:mm"),
                sentiment = message.SentimentLabel
            });
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult CreateMessage()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> CreateMessage(Message message)
        {
            var error = ValidateMessage(message);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(message);
            }

            message.SentimentLabel = await AnalyzeMessageAsync(message.MessageText);
            message.CreatedDate = DateTime.Now;

            _context.Messages.Add(message);
            _context.SaveChanges();
            return RedirectToAction("MessageList");
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult DeleteMessage(int id)
        {
            var value = _context.Messages.Find(id);
            if (value != null)
            {
                _context.Messages.Remove(value);
                _context.SaveChanges();
            }

            return RedirectToAction("MessageList");
        }

        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult UpdateMessage(int id)
        {
            var value = _context.Messages.Find(id);
            if (value == null)
                return RedirectToAction("MessageList");

            return View(value);
        }

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> UpdateMessage(Message message)
        {
            var error = ValidateMessage(message);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(message);
            }

            // Not: Formda sadece müşteri, konu ve içerik var. Direkt Update(message) deyince durum etiketi null,
            // tarih de 01.01.0001 gidiyordu ve kayıt hata veriyordu. Kaydı veritabanından alıp sadece değişen alanları yazıyorum.
            var value = _context.Messages.Find(message.MessageId);
            if (value == null)
                return RedirectToAction("MessageList");

            // İçerik değiştiyse toksiklik analizi eski metne ait kalmasın, yeniden yaptırıyorum
            if (value.MessageText != message.MessageText)
                value.SentimentLabel = await AnalyzeMessageAsync(message.MessageText);

            value.CustomerId = message.CustomerId;
            value.MessageSubject = message.MessageSubject;
            value.MessageText = message.MessageText;

            _context.SaveChanges();
            return RedirectToAction("MessageList");
        }

        private string? ValidateMessage(Message message)
        {
            if (!_context.Customers.Any(x => x.CustomerId == message.CustomerId))
                return message.CustomerId == 0 ? "Lütfen listeden bir müşteri seçin." : $"{message.CustomerId} numaralı bir müşteri bulunamadı.";

            if (string.IsNullOrWhiteSpace(message.MessageSubject) || string.IsNullOrWhiteSpace(message.MessageText))
                return "Konu ve mesaj içeriği boş bırakılamaz.";

            return null;
        }

        // Not: Mesajın toksik olup olmadığını Hugging Face üzerindeki hazır modellerle kontrol ediyorum.
        // Toksiklik modeli (toxic-bert) İngilizce çalıştığı için önce mesajı Türkçeden İngilizceye çeviriyorum.
        // Api anahtarını koda yazmıyorum, User Secrets'tan (HuggingFace:ApiKey) okunuyor.
        // Anahtar yoksa ya da servis cevap vermezse mesaj yine kaydediliyor, sadece etiketi farklı oluyor.
        private async Task<string> AnalyzeMessageAsync(string messageText)
        {
            var apiKey = _configuration["HuggingFace:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return "Analiz Edilmedi";

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            client.DefaultRequestHeaders.Add("User-Agent", "OrderInsight/1.0");
            client.DefaultRequestHeaders.Add("Accept", "application/json");

            try
            {
                //Türkçe - İngilizce Çeviri Modeli
                var translateRequestBody = new
                {
                    inputs = messageText
                };
                var translateJson = JsonSerializer.Serialize(translateRequestBody);
                var translateContent = new StringContent(translateJson, Encoding.UTF8, "application/json");

                var translateResponse = await client.PostAsync("https://router.huggingface.co/hf-inference/models/Helsinki-NLP/opus-mt-tr-en", translateContent);
                var translateResponseString = await translateResponse.Content.ReadAsStringAsync();

                // Çeviri başarısız olursa orijinal metinle devam ediyorum
                string englishText = messageText;
                if (translateResponseString.TrimStart().StartsWith("["))
                {
                    var translateDoc = JsonDocument.Parse(translateResponseString);
                    englishText = translateDoc.RootElement[0].GetProperty("translation_text").GetString() ?? messageText;
                }

                //Toksiklik Kontrolü
                var toxicRequestBody = new
                {
                    inputs = englishText
                };
                var toxicJson = JsonSerializer.Serialize(toxicRequestBody);
                var toxicContent = new StringContent(toxicJson, Encoding.UTF8, "application/json");

                var toxicResponse = await client.PostAsync("https://router.huggingface.co/hf-inference/models/unitary/toxic-bert", toxicContent);
                var toxicResponseString = await toxicResponse.Content.ReadAsStringAsync();

                // Cevap dizi değilse servis hata dönmüştür (yanlış anahtar, model yükleniyor vs.)
                if (!toxicResponseString.TrimStart().StartsWith("["))
                    return "Analiz Edilemedi";

                // Model her etiket için (toxic, insult, threat...) bir skor dönüyor. Herhangi biri 0.5'i geçtiyse toksik sayıyorum.
                var toxicDoc = JsonDocument.Parse(toxicResponseString);
                foreach (var item in toxicDoc.RootElement[0].EnumerateArray())
                {
                    double score = item.GetProperty("score").GetDouble();
                    if (score > 0.5)
                        return "Toksik İçerik";
                }

                return "Uygun İçerik";
            }
            catch (Exception)
            {
                // Not: Burada önceden hata metninin tamamı (stack trace dahil) etikete yazılıp listede görünüyordu.
                return "Analiz Edilemedi";
            }
        }
    }
}
