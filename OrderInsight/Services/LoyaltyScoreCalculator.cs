namespace OrderInsight.Services
{
    // Not: Sadakat skorunun kuralları önce controller'ın içindeydi. Buraya ayırmamın sebebi test yazabilmek:
    // veritabanına ya da web isteğine ihtiyaç duymayan saf hesaplama olduğu için birim testiyle doğrulaması çok kolay
    // (OrderInsight.Tests projesindeki LoyaltyScoreCalculatorTests).
    //
    // RFM: Recency (son alışverişten bu yana geçen gün), Frequency (sipariş sayısı), Monetary (toplam harcama)
    public static class LoyaltyScoreCalculator
    {
        public const string Loyal = "Sadık";
        public const string Potential = "Potansiyel";
        public const string Risky = "Riskli";

        public static double RecencyScore(double days) => days switch
        {
            <= 30 => 100,
            <= 90 => 75,
            <= 180 => 50,
            <= 365 => 25,
            _ => 10
        };

        public static double FrequencyScore(double orders) => orders switch
        {
            >= 20 => 100,
            >= 10 => 80,
            >= 5 => 60,
            >= 2 => 40,
            >= 1 => 20,
            _ => 10
        };

        public static double MonetaryScore(double spent) => spent switch
        {
            >= 5000 => 100,
            >= 3000 => 80,
            >= 1000 => 60,
            >= 500 => 40,
            >= 100 => 20,
            _ => 10
        };

        // Ağırlıklı ortalama: yakın zamanda alışveriş yapmış olmak en önemli kriter (%40), diğer ikisi %30'ar
        public static double Calculate(double daysSinceLastOrder, double orderCount, double totalSpent)
        {
            return (RecencyScore(daysSinceLastOrder) * 0.4) + (FrequencyScore(orderCount) * 0.3) + (MonetaryScore(totalSpent) * 0.3);
        }

        public static string GetSegment(double score)
        {
            if (score >= 80) return Loyal;
            if (score >= 50) return Potential;
            return Risky;
        }
    }
}
