namespace OrderInsight.Models
{
    // Aramalı seçim kutusunun (_EntityPicker partial) ayarları
    public class EntityPickerViewModel
    {
        public string FieldName { get; set; }     // Formda gönderilecek alan adı: "ProductId", "CustomerId"
        public string Label { get; set; }
        public string SearchUrl { get; set; }     // "/Product/Search" ya da "/Customer/Search"
        public int SelectedId { get; set; }
        public string Placeholder { get; set; }

        public static EntityPickerViewModel Product(int selectedId) => new EntityPickerViewModel
        {
            FieldName = "ProductId",
            Label = "Ürün",
            SearchUrl = "/Product/Search",
            SelectedId = selectedId,
            Placeholder = "Ürün adı yazın (en az 2 harf)..."
        };

        public static EntityPickerViewModel Customer(int selectedId) => new EntityPickerViewModel
        {
            FieldName = "CustomerId",
            Label = "Müşteri",
            SearchUrl = "/Customer/Search",
            SelectedId = selectedId,
            Placeholder = "Müşteri adı ya da e-posta yazın (en az 2 harf)..."
        };
    }
}
