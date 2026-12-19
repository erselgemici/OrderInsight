using OrderInsight.Services;

namespace OrderInsight.Tests
{
    // Not: Sadakat skoru eşik değerleriyle çalışıyor (30 gün, 90 gün, 5 sipariş, 1000 € ...). Bu tür kodda hata
    // en çok sınır değerlerde çıkar ("30 gün dahil mi?"), o yüzden testlerde özellikle sınırların iki yanını deniyorum.
    public class LoyaltyScoreCalculatorTests
    {
        [Theory]
        [InlineData(0, 100)]
        [InlineData(30, 100)]
        [InlineData(31, 75)]
        [InlineData(90, 75)]
        [InlineData(91, 50)]
        [InlineData(180, 50)]
        [InlineData(181, 25)]
        [InlineData(365, 25)]
        [InlineData(366, 10)]
        [InlineData(double.MaxValue, 10)] // hiç siparişi olmayan müşteri
        public void RecencyScore_SinirDegerlerde_DogruPuaniVerir(double days, double expected)
        {
            Assert.Equal(expected, LoyaltyScoreCalculator.RecencyScore(days));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 20)]
        [InlineData(2, 40)]
        [InlineData(4, 40)]
        [InlineData(5, 60)]
        [InlineData(9, 60)]
        [InlineData(10, 80)]
        [InlineData(19, 80)]
        [InlineData(20, 100)]
        [InlineData(500, 100)]
        public void FrequencyScore_SinirDegerlerde_DogruPuaniVerir(double orders, double expected)
        {
            Assert.Equal(expected, LoyaltyScoreCalculator.FrequencyScore(orders));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(99.99, 10)]
        [InlineData(100, 20)]
        [InlineData(499.99, 20)]
        [InlineData(500, 40)]
        [InlineData(1000, 60)]
        [InlineData(2999.99, 60)]
        [InlineData(3000, 80)]
        [InlineData(5000, 100)]
        public void MonetaryScore_SinirDegerlerde_DogruPuaniVerir(double spent, double expected)
        {
            Assert.Equal(expected, LoyaltyScoreCalculator.MonetaryScore(spent));
        }

        [Fact]
        public void Calculate_EnIyiMusteri_100Alir()
        {
            var score = LoyaltyScoreCalculator.Calculate(daysSinceLastOrder: 3, orderCount: 40, totalSpent: 9000);

            Assert.Equal(100, score, precision: 5);
        }

        [Fact]
        public void Calculate_HicSiparisiOlmayanMusteri_10Alir()
        {
            var score = LoyaltyScoreCalculator.Calculate(daysSinceLastOrder: double.MaxValue, orderCount: 0, totalSpent: 0);

            Assert.Equal(10, score, precision: 5);
        }

        [Fact]
        public void Calculate_AgirliklariDogruUygular()
        {
            // Recency 75 (60 gün), Frequency 60 (7 sipariş), Monetary 40 (700 €)
            // 75 * 0.4 + 60 * 0.3 + 40 * 0.3 = 30 + 18 + 12 = 60
            var score = LoyaltyScoreCalculator.Calculate(60, 7, 700);

            Assert.Equal(60, score, precision: 5);
        }

        [Fact]
        public void Calculate_SonAlisverisEskidikce_SkorDuser()
        {
            var recent = LoyaltyScoreCalculator.Calculate(10, 12, 2000);
            var old = LoyaltyScoreCalculator.Calculate(400, 12, 2000);

            Assert.True(old < recent);
        }

        [Theory]
        [InlineData(100, LoyaltyScoreCalculator.Loyal)]
        [InlineData(80, LoyaltyScoreCalculator.Loyal)]
        [InlineData(79.99, LoyaltyScoreCalculator.Potential)]
        [InlineData(50, LoyaltyScoreCalculator.Potential)]
        [InlineData(49.99, LoyaltyScoreCalculator.Risky)]
        [InlineData(10, LoyaltyScoreCalculator.Risky)]
        public void GetSegment_SkoraGoreDogruGrubuVerir(double score, string expected)
        {
            Assert.Equal(expected, LoyaltyScoreCalculator.GetSegment(score));
        }
    }
}
