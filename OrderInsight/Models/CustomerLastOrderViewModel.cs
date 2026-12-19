namespace OrderInsight.Models
{
    // Müşteri detay sayfasında listelenen ve yapay zeka analizine gönderilen son siparişler
    public class CustomerLastOrderViewModel
    {
        public DateTime OrderDate { get; set; }
        public string Product { get; set; }
        public string Category { get; set; }
        public int Quantity { get; set; }
        public double UnitPrice { get; set; }
        public double TotalPrice { get; set; }
    }
}
