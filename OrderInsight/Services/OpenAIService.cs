using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace OrderInsight.Services
{
    // Not: OpenAI'a istek atan kod iki ayrı component'te (sipariş analizi ve yorum analizi) kopyala-yapıştır duruyordu.
    // İkisini de buraya topladım: anahtar kontrolü, istek, hata durumları ve cevabın temizlenmesi tek yerde.
    public class OpenAIService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OpenAIService> _logger;

        public OpenAIService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<OpenAIService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        // Api anahtarı User Secrets'tan okunuyor (OpenAI:ApiKey), kodda ya da appsettings'te durmuyor
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_configuration["OpenAI:ApiKey"]);

        public async Task<OpenAIResult> GetCompletionAsync(string systemMessage, string prompt)
        {
            if (!IsConfigured)
                return OpenAIResult.Fail("Yapay zeka analizi için OpenAI anahtarı tanımlı değil. Anahtarı User Secrets'a \"OpenAI:ApiKey\" adıyla ekledikten sonra analiz bu alanda görünecek.");

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(60);
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _configuration["OpenAI:ApiKey"]);

            var requestBody = new
            {
                model = _configuration["OpenAI:Model"] ?? "gpt-4o-mini",
                messages = new[]
                {
                    new { role = "system", content = systemMessage },
                    new { role = "user", content = prompt }
                },
                temperature = 0.5
            };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            // Adres ayardan okunuyor, OpenAI uyumlu başka bir servis kullanılacaksa sadece ayarı değiştirmek yetiyor
            var baseUrl = (_configuration["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1").TrimEnd('/');

            try
            {
                var response = await httpClient.PostAsync($"{baseUrl}/chat/completions", content);
                var responseString = await response.Content.ReadAsStringAsync();

                // Anahtar yanlışsa ya da kota bittiyse cevapta "choices" alanı olmuyor, eski kod burada patlıyordu
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("OpenAI isteği başarısız oldu. Durum kodu: {StatusCode}", (int)response.StatusCode);
                    return OpenAIResult.Fail($"OpenAI servisi hata döndü ({(int)response.StatusCode}). Api anahtarını ve kullanım kotasını kontrol edin.");
                }

                var doc = JsonDocument.Parse(responseString);
                var completion = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                if (string.IsNullOrWhiteSpace(completion))
                    return OpenAIResult.Fail("OpenAI boş bir cevap döndü. Sayfayı yenileyip tekrar deneyin.");

                return OpenAIResult.Ok(CleanHtml(completion));
            }
            catch (Exception ex)
            {
                // İnternet yoksa, istek zaman aşımına uğradıysa ya da cevap beklenen biçimde değilse
                _logger.LogWarning(ex, "OpenAI servisine ulaşılamadı.");
                return OpenAIResult.Fail("OpenAI servisine ulaşılamadı. İnternet bağlantısını kontrol edip tekrar deneyin.");
            }
        }

        // Not: Modelden gelen html sayfaya Html.Raw ile basılıyor. Model bazen cevabı ```html bloğuna sarıyor,
        // ayrıca içine script sızması ihtimaline karşı (prompt injection) tehlikeli kısımları ayıklıyorum.
        private static string CleanHtml(string html)
        {
            html = html.Replace("```html", "").Replace("```", "");
            html = Regex.Replace(html, @"<\s*(script|style|iframe|object|embed)[^>]*>.*?<\s*/\s*\1\s*>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            html = Regex.Replace(html, @"<\s*/?\s*(script|style|iframe|object|embed|link|meta)[^>]*>", "", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"\son\w+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", "", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"javascript\s*:", "", RegexOptions.IgnoreCase);
            return html.Trim();
        }
    }

    public class OpenAIResult
    {
        public bool Success { get; private set; }
        public string Content { get; private set; } = "";
        public string Error { get; private set; } = "";

        public static OpenAIResult Ok(string content) => new OpenAIResult { Success = true, Content = content };
        public static OpenAIResult Fail(string error) => new OpenAIResult { Success = false, Error = error };
    }
}
