namespace OrderInsight.Entities
{
    public class Order
    {
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int CustomerId { get; set; }
        public int Quantity { get; set; }

        // Not: Önceden siparişte fiyat tutulmuyordu, tutar her yerde Quantity * Product.UnitPrice olarak hesaplanıyordu.
        // Bu durumda bir ürünün fiyatı güncellenince o ürünün eski siparişlerinin tutarı (ve bütün ciro rakamları) da değişiyordu.
        // Sipariş anındaki birim fiyatı burada saklıyorum; tutar hesaplarının hepsi artık bu alanı kullanıyor.
        public double UnitPrice { get; set; }

        public string PaymentMethod { get; set; }
        public string OrderStatus { get; set; }
        public DateTime OrderDate { get; set; }
        public string OrderNotes { get; set; }

        // Navigation property'ler: Include ya da Select ile ilişkili ürün ve müşteriye ulaşmak için
        public Product Product { get; set; }
        public Customer Customer { get; set; }
    }
}
