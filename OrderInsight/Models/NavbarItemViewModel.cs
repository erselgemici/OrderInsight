namespace OrderInsight.Models
{
    // Üst menüdeki bildirim ve sipariş durumu açılır listelerinde kullanılan satır modeli
    public class NavbarItemViewModel
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public string CssClass { get; set; }
        public string Url { get; set; }
        public int Percentage { get; set; }
    }
}
