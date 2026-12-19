using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerAnalyticsViewComponents
{
    public class _CustomerAnalyticsCategoryOnChartSegmentComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;
        private readonly IMemoryCache _cache;

        public _CustomerAnalyticsCategoryOnChartSegmentComponentPartial(OrderInsightContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IViewComponentResult Invoke()
        {
            // Sonuç 5 dakikalığına bellekte tutuluyor (nedeni StatisticsController.TextualStatistics içindeki notta yazıyor)
            var data = _cache.GetOrCreate("CustomerCategoryChart", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return ComputeCustomerCategoryChart();
            })!;

            // Hesaplanan değerleri view'ın okuduğu ViewData'ya aktarıyorum (ViewBag.X ile ViewData["X"] aynı şey)
            foreach (var item in data)
                ViewData[item.Key] = item.Value;

            return View();
        }

        private Dictionary<string, object?> ComputeCustomerCategoryChart()
        {
            var data = new Dictionary<string, object?>();

            #region Statistics

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // Not: Bu sayfadaki iki sorguda da Include + AsEnumerable() vardı. Yani önce bütün siparişler ürün ve
            // kategorileriyle beraber belleğe çekiliyor, gruplama sonra C# tarafında yapılıyordu. Yüz binlerce satırda
            // sayfa saniyelerce açılmıyordu. GroupBy'ı veritabanına bıraktım, uygulamaya sadece özet satırlar geliyor.
            var topCategoriesToday = _context.Orders
                .Where(x => x.OrderDate >= today && x.OrderDate < tomorrow)
                .GroupBy(o => o.Product.Category.CategoryName)
                .Select(g => new
                {
                    CategoryName = g.Key,
                    OrderCount = g.Count()
                }).OrderByDescending(x => x.OrderCount)
                .Take(3)
                .ToList();

            // Bugün henüz 3 farklı kategoriden sipariş gelmemiş olabilir, o yüzden tek tek kontrol ediliyor
            if (topCategoriesToday.Count > 0)
            {
                data["TopCategory1Name"] = topCategoriesToday[0].CategoryName;
                data["TopCategory1Count"] = topCategoriesToday[0].OrderCount;
            }

            if (topCategoriesToday.Count > 1)
            {
                data["TopCategory2Name"] = topCategoriesToday[1].CategoryName;
                data["TopCategory2Count"] = topCategoriesToday[1].OrderCount;
            }

            if (topCategoriesToday.Count > 2)
            {
                data["TopCategory3Name"] = topCategoriesToday[2].CategoryName;
                data["TopCategory3Count"] = topCategoriesToday[2].OrderCount;
            }

            #endregion

            #region Charts

            //Tüm Siparişleri Kategori Adı ve Yıla Göre Gruplama İşlemi
            var categoryData = _context.Orders
                .GroupBy(o => new
                {
                    Year = o.OrderDate.Year,
                    CategoryName = o.Product.Category.CategoryName
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    CategoryName = g.Key.CategoryName,
                    OrderCount = g.Count()
                })
                .OrderBy(x => x.Year)
                .ToList();

            //Her Bir Kategorinin Toplam Satış Sayısı
            var topCategories = categoryData
                .GroupBy(x => x.CategoryName)
                .Select(g => new
                {
                    CategoryName = g.Key,
                    TotalOrders = g.Sum(x => x.OrderCount)
                })
                .OrderByDescending(x => x.TotalOrders)
                .Take(5)
                .Select(x => x.CategoryName)
                .ToList();

            //Sadece bu 5 kategoriye ait verilerin listesi
            var filteredData = categoryData
                .Where(x => topCategories.Contains(x.CategoryName)).ToList();

            var years = filteredData.Select(x => x.Year).Distinct().OrderBy(x => x).ToList();

            // ApexCharts her seri için { name, data: [yıllara göre adetler] } bekliyor
            var chartSeries = topCategories.Select(category => new
            {
                name = category,
                data = years.Select(y => filteredData.FirstOrDefault(cd => cd.CategoryName == category && cd.Year == y)?.OrderCount ?? 0).ToList()
            }).ToList();

            data["Years"] = years;
            data["Series"] = chartSeries;

            #endregion

            return data;
        }
    }
}
