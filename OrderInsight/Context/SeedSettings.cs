namespace OrderInsight.Context
{
    // Not: appsettings.json içindeki "SeedSettings" bölümünün karşılığı.
    // Kaç müşteri, kaç ürün, kaç sipariş üretileceğini koddan değil ayardan okuyorum,
    // böylece zayıf bir makinede sayıları düşürüp daha hızlı ayağa kaldırmak mümkün.
    public class SeedSettings
    {
        public bool Enabled { get; set; } = true;
        public int CustomerCount { get; set; } = 25000;
        public int ProductCount { get; set; } = 2400;
        public int OrderCount { get; set; } = 500000;
        public int ReviewCount { get; set; } = 10000;
        public int MessageCount { get; set; } = 150;
    }
}
