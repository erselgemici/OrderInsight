using System.Text.RegularExpressions;

namespace OrderInsight.Services
{
    // Not: Yapay zekadan gelen html sayfaya Html.Raw ile basılıyor. Model bazen cevabı ```html bloğuna sarıyor,
    // ayrıca içine script sızması ihtimaline karşı (prompt injection) tehlikeli kısımları ayıklıyorum.
    // Testi kolay olsun diye OpenAIService'ten ayrı bir sınıfa aldım.
    public static class HtmlCleaner
    {
        public static string Clean(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
                return "";

            html = html.Replace("```html", "").Replace("```", "");

            // İçeriğiyle birlikte kaldırılacak etiketler
            html = Regex.Replace(html, @"<\s*(script|style|iframe|object|embed)[^>]*>.*?<\s*/\s*\1\s*>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);

            // Kapanışı olmayan / tek başına kalan tehlikeli etiketler
            html = Regex.Replace(html, @"<\s*/?\s*(script|style|iframe|object|embed|link|meta)[^>]*>", "", RegexOptions.IgnoreCase);

            // onclick, onerror gibi olay öznitelikleri
            html = Regex.Replace(html, @"\son\w+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", "", RegexOptions.IgnoreCase);

            // href="javascript:..." bağlantıları
            html = Regex.Replace(html, @"javascript\s*:", "", RegexOptions.IgnoreCase);

            return html.Trim();
        }
    }
}
