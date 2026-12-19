using OrderInsight.Models;

namespace OrderInsight.Tests
{
    public class PagerViewModelTests
    {
        [Fact]
        public void GetUrl_ParametresizAdreste_SoruIsaretiyleEkler()
        {
            var pager = new PagerViewModel { BaseUrl = "/Customer/CustomerList", CurrentPage = 1, TotalPages = 5 };

            Assert.Equal("/Customer/CustomerList?page=3", pager.GetUrl(3));
        }

        [Fact]
        public void GetUrl_ParametreliAdreste_VeIsaretiyleEkler()
        {
            // Arama ya da filtre varken sayfa değiştirince filtre kaybolmamalı
            var pager = new PagerViewModel { BaseUrl = "/Customer/CustomerList?search=berlin", CurrentPage = 1, TotalPages = 5 };

            Assert.Equal("/Customer/CustomerList?search=berlin&page=2", pager.GetUrl(2));
        }
    }
}
