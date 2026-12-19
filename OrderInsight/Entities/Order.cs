namespace OrderInsight.Entities
{
    // Not: Siparişte fiyat alanı yok. Tutar her yerde Quantity * Product.UnitPrice olarak hesaplanıyor.
    // Yani bir ürünün fiyatı güncellenirse o ürünün eski siparişlerinin tutarı da değişmiş oluyor.
    // Gerçek bir projede sipariş anındaki birim fiyatın ayrı bir kolonda saklanması gerekir, burada yapıyı değiştirmedim.
    public class Order
    {
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int CustomerId { get; set; }
        public int Quantity { get; set; }
        public string PaymentMethod { get; set; }
        public string OrderStatus { get; set; }
        public DateTime OrderDate { get; set; }
        public string OrderNotes { get; set; }

        // Navigation property'ler: Include ya da Select ile ilişkili ürün ve müşteriye ulaşmak için
        public Product Product { get; set; }
        public Customer Customer { get; set; }
    }
}
