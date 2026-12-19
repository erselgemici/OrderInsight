namespace OrderInsight.Entities
{
    // Not: Yapay zeka analizleri her sayfa açılışında OpenAI'dan yeniden isteniyordu. Hem her seferinde 5-10 saniye
    // bekletiyor hem de her istek ücretli. Üretilen analizi bu tabloda saklıyorum; sayfa önce buraya bakıyor,
    // kullanıcı "Analizi Yenile" derse kayıt silinip yeniden üretiliyor.
    public class CustomerAnalysis
    {
        public int CustomerAnalysisId { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }

        // Analizin türü: sipariş analizi mi yorum analizi mi (AnalysisTypes sınıfındaki sabitler)
        public string AnalysisType { get; set; }

        // OpenAI'dan gelen ve temizlenmiş html
        public string Content { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public static class AnalysisTypes
    {
        public const string Order = "Order";
        public const string Review = "Review";
    }
}
