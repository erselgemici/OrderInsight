namespace OrderInsight.Models
{
    // Sayfalama linklerini çizen _Pager partial'ının modeli
    public class PagerViewModel
    {
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }

        // Sayfa numarası hariç adres. Örnek: "/Customer/CustomerList?search=ali" -> sonuna &page=3 eklenir
        public string BaseUrl { get; set; }

        public string GetUrl(int page)
        {
            var separator = BaseUrl.Contains('?') ? "&" : "?";
            return $"{BaseUrl}{separator}page={page}";
        }
    }
}
