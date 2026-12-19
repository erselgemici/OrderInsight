using OrderInsight.Services;

namespace OrderInsight.Tests
{
    // Yapay zekadan gelen html sayfaya basılmadan önce temizleniyor; tehlikeli içeriğin gerçekten ayıklandığını doğruluyorum
    public class HtmlCleanerTests
    {
        [Fact]
        public void Clean_ScriptEtiketiniIcerigiyleBirlikteKaldirir()
        {
            var result = HtmlCleaner.Clean("<h4>Başlık</h4><script>alert('x')</script><p>Metin</p>");

            Assert.DoesNotContain("script", result, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("alert", result);
            Assert.Contains("<h4>Başlık</h4>", result);
            Assert.Contains("<p>Metin</p>", result);
        }

        [Fact]
        public void Clean_BuyukHarfliVeCokSatirliScriptiDeKaldirir()
        {
            var result = HtmlCleaner.Clean("<p>a</p><SCRIPT type=\"text/javascript\">\n var x = 1;\n</SCRIPT><p>b</p>");

            Assert.Equal("<p>a</p><p>b</p>", result);
        }

        [Fact]
        public void Clean_OlayOzniteliginiKaldirir()
        {
            var result = HtmlCleaner.Clean("<p onclick=\"alert(1)\" class=\"x\">Metin</p><img src=\"a.png\" onerror='hack()'>");

            Assert.DoesNotContain("onclick", result);
            Assert.DoesNotContain("onerror", result);
            Assert.Contains("class=\"x\"", result);
        }

        [Fact]
        public void Clean_JavascriptBaglantisiniEtkisizlestirir()
        {
            var result = HtmlCleaner.Clean("<a href=\"javascript:alert(1)\">tıkla</a>");

            Assert.DoesNotContain("javascript:", result, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Clean_KodBlogundanCikarir()
        {
            var result = HtmlCleaner.Clean("```html\n<h4>Başlık</h4>\n```");

            Assert.Equal("<h4>Başlık</h4>", result);
        }

        [Fact]
        public void Clean_IframeVeStyleEtiketleriniKaldirir()
        {
            var result = HtmlCleaner.Clean("<style>body{display:none}</style><iframe src=\"http://x\"></iframe><p>ok</p>");

            Assert.Equal("<p>ok</p>", result);
        }

        [Fact]
        public void Clean_ZararsizHtmlyeDokunmaz()
        {
            var html = "<h4>👤 Müşteri Profili</h4><p><b>Ad:</b> Ayşe</p><ul><li>Kozmetik – 3 sipariş</li></ul>";

            Assert.Equal(html, HtmlCleaner.Clean(html));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Clean_BosGirdiIcinBosMetinDoner(string? html)
        {
            Assert.Equal("", HtmlCleaner.Clean(html));
        }
    }
}
