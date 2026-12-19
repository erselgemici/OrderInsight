using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;
using OrderInsight.Context;
using OrderInsight.Dtos.LoyaltyDtos;
using OrderInsight.Dtos.LoyaltyMLDtos;
using OrderInsight.Entities;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    // Not: Bu sayfalar önce sadece İtalya'nın 8 şehri için yazılmıştı (ülke ve şehirler kodun içinde sabitti).
    // Ülke ve şehir artık sayfadaki filtreden seçiliyor, liste de sayfalanıyor.
    public class CustomerLoyaltyController : Controller
    {
        private const int PageSize = 25;

        private readonly OrderInsightContext _context;
        private readonly MLContext _mlContext;
        private readonly string _modelPath;

        public CustomerLoyaltyController(OrderInsightContext context, MLContext mlContext, IWebHostEnvironment environment)
        {
            _context = context;
            _mlContext = mlContext;

            // Not: Model dosyası "wwwroot/mlmodels/..." diye göreli yolla kaydediliyordu, uygulama farklı bir klasörden
            // başlatılınca yol tutmuyordu. WebRootPath üzerinden tam yolu oluşturuyorum.
            _modelPath = Path.Combine(environment.WebRootPath, "mlmodels", "LoyaltyScoreModel.zip");
        }

        public IActionResult LoyaltyScore(string? country, string? city, int page = 1)
        {
            country = PrepareFilters(country, ref city);

            var loyaltScores = GetCustomerSummaries(country, city)
                .Select(x =>
                {
                    var daySinceLastOrder = (x.LastOrderDate.HasValue)
                        ? (DateTime.Now - x.LastOrderDate.Value).TotalDays
                        : double.MaxValue;

                    // RFM: Recency (ne kadar yakın zamanda), Frequency (ne sıklıkta), Monetary (ne kadar harcamış)
                    double loyaltyScore = (RecencyScore(daySinceLastOrder) * 0.4) + (FrequencyScore(x.TotalOrders) * 0.3) + (MonetaryScore(x.TotalSpent) * 0.3);

                    return new LoyaltyScoreDto
                    {
                        CustomerId = x.CustomerId,
                        CustomerName = x.CustomerName,
                        City = x.City,
                        TotalOrders = x.TotalOrders,
                        TotalSpent = Math.Round(x.TotalSpent, 2),
                        LastOrderDate = x.LastOrderDate,
                        LoyaltyScore = Math.Round(loyaltyScore, 2)
                    };
                }).OrderByDescending(x => x.LoyaltyScore).ThenByDescending(x => x.TotalSpent).ToList();

            // Özet kartları: skorlara göre müşterileri üç gruba ayırıyorum
            ViewBag.TotalCustomers = loyaltScores.Count;
            ViewBag.LoyalCount = loyaltScores.Count(x => x.LoyaltyScore >= 80);
            ViewBag.PotentialCount = loyaltScores.Count(x => x.LoyaltyScore >= 50 && x.LoyaltyScore < 80);
            ViewBag.RiskyCount = loyaltScores.Count(x => x.LoyaltyScore < 50);
            ViewBag.AverageScore = loyaltScores.Count == 0 ? 0 : Math.Round(loyaltScores.Average(x => x.LoyaltyScore), 1);

            return View(GetPage(loyaltScores, page, "LoyaltyScore", country, city));
        }

        public IActionResult LoyaltyScoreWithML(string? country, string? city, int page = 1)
        {
            country = PrepareFilters(country, ref city);

            //Seçilen Ülke / Şehirdeki Müşterilerin Özetleri
            var data = GetCustomerSummaries(country, city)
              .Select(c =>
              {
                  //Son siparişin üzerinden kaç gün geçtiğini hesaplama (hiç siparişi yoksa 999 gün sayıyorum)
                  var daySince = c.LastOrderDate.HasValue ? Math.Round((DateTime.Now - c.LastOrderDate.Value).TotalDays) : 999;

                  //Rfm Metrikleri
                  double recency = daySince;
                  double frequency = c.TotalOrders;
                  double monetary = Math.Round(c.TotalSpent, 2);

                  //Loyalty Score ağırlıklı ortalamanın bulunması
                  double loyalty = (RecencyScore(recency) * 0.4) +
                                 (FrequencyScore(frequency) * 0.3) +
                                 (MonetaryScore(monetary) * 0.3);

                  //ML .Net'e gidecek Veri Listesi
                  return new LoyaltyScoreMLDataDto
                  {
                      CustomerName = c.CustomerName,
                      Recency = (float)recency,
                      Frequency = (float)frequency,
                      Monetary = (float)monetary,
                      LoyaltyScore = (float)loyalty
                  };
              }).ToList();

            // Not: Çok az müşteriyle model eğitmek anlamlı değil (eğitim / test ayrımı bile yapılamıyor), bilgi mesajıyla boş tablo gösteriyorum
            if (data.Count < 50)
            {
                ViewBag.Info = $"Seçilen filtrede {data.Count} müşteri var. Model eğitmek için en az 50 müşteri gerekiyor; şehir filtresini kaldırıp tekrar deneyin.";
                return View(GetPage(new List<ResultLoyaltyScoreMLDto>(), 1, "LoyaltyScoreWithML", country, city));
            }

            //ML İşlemleri
            IDataView dataView = _mlContext.Data.LoadFromEnumerable(data);

            // Not: Modelin ne kadar iyi öğrendiğini görebilmek için veriyi ikiye ayırıyorum:
            // %80'iyle model eğitiliyor, hiç görmediği %20'lik kısımla test ediliyor.
            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 1);

            //Pipeline
            // Not: Buradaki fikir şu: yukarıda skoru kural tabanlı (switch'lerle) hesapladık. Şimdi aynı skoru
            // R, F, M değerlerinden öğrenen bir regresyon modeli eğitiyoruz ve tahminiyle gerçek skoru yan yana gösteriyoruz.
            //
            // Burada önceden SDCA (doğrusal regresyon) kullanılıyordu. Ama bizim skor basamak basamak artıyor
            // (30 güne kadar 100 puan, 90 güne kadar 75 puan...) ve doğrusal bir model basamakları öğrenemiyor:
            // çok harcama yapan müşteriler için 100'lük skalada 260 gibi, bazıları için eksi tahminler üretiyordu.
            // Karar ağacı tabanlı FastTree bu tür eşik değerlerini doğrudan öğrenebildiği için onunla değiştirdim.
            // (FastTree paketi projede zaten ekliydi ama hiçbir yerde kullanılmıyordu.)
            var pipeline = _mlContext.Transforms
                    .Concatenate("Features", "Recency", "Frequency", "Monetary")
                    .Append(_mlContext.Regression.Trainers.FastTree(
                        labelColumnName: "LoyaltyScore",
                        numberOfLeaves: 20,
                        numberOfTrees: 100,
                        minimumExampleCountPerLeaf: 5));

            //Modeli Eğitme
            var model = pipeline.Fit(split.TrainSet);

            //Modeli Test Verisiyle Değerlendirme
            // R²: 1'e ne kadar yakınsa model o kadar iyi. MAE: tahminler ortalama kaç puan sapıyor.
            var metrics = _mlContext.Regression.Evaluate(model.Transform(split.TestSet), labelColumnName: "LoyaltyScore");
            ViewBag.RSquared = Math.Round(metrics.RSquared, 3);
            ViewBag.MeanAbsoluteError = Math.Round(metrics.MeanAbsoluteError, 2);
            ViewBag.CustomerCount = data.Count;

            //Modeli Kaydet (klasör yoksa önce oluştur)
            Directory.CreateDirectory(Path.GetDirectoryName(_modelPath)!);
            _mlContext.Model.Save(model, dataView.Schema, _modelPath);

            //Tahmin Metodu
            var predictionEngine = _mlContext.Model.CreatePredictionEngine<LoyaltyScoreMLDataDto, LoyaltyScoreMLPredictionDto>(model);

            //Her müşteri için ML .Net Tahmini
            var results = data.Select(x =>
            {
                var prediction = predictionEngine.Predict(new LoyaltyScoreMLDataDto
                {
                    Recency = x.Recency,
                    Frequency = x.Frequency,
                    Monetary = x.Monetary
                });

                return new ResultLoyaltyScoreMLDto
                {
                    CustomerName = x.CustomerName,
                    Recency = x.Recency,
                    Frequency = x.Frequency,
                    Monetary = x.Monetary,
                    ActualLoyaltyScore = Math.Round(x.LoyaltyScore, 2),
                    // Model nadiren 100'ün birkaç küsurat üstünde ya da 0'ın altında değer üretebiliyor, skalanın dışına taşmasın
                    PredictedLoyaltyScore = Math.Round(Math.Clamp(prediction.LoyaltyScore, 0, 100), 2)
                };
            }).OrderByDescending(x => x.PredictedLoyaltyScore).ThenByDescending(x => x.Monetary).ToList();

            return View(GetPage(results, page, "LoyaltyScoreWithML", country, city));
        }

        #region Yardımcı Metotlar

        private class CustomerSummary
        {
            public int CustomerId { get; set; }
            public string CustomerName { get; set; }
            public string City { get; set; }
            public int TotalOrders { get; set; }
            public double TotalSpent { get; set; }
            public DateTime? LastOrderDate { get; set; }
        }

        // Not: Önceden Include ile müşterilerin bütün siparişleri ve ürünleri belleğe çekilip toplamlar C# tarafında alınıyordu.
        // Toplamları (sipariş sayısı, harcama, son tarih) veritabanına hesaplatıyorum, uygulamaya müşteri başına tek satır geliyor.
        // Ayrıca eski filtrede parantez hatası vardı (ülke == "İtalya" && şehir == "Parma" || şehir == "Bologna" || ...):
        // && işlemi || işleminden önce çalıştığı için ülke şartı sadece ilk şehre uygulanıyordu.
        private List<CustomerSummary> GetCustomerSummaries(string country, string? city)
        {
            var query = _context.Customers.Where(c => c.CustomerCountry == country);

            if (!string.IsNullOrEmpty(city))
                query = query.Where(c => c.CustomerCity == city);

            return query
                .Select(c => new CustomerSummary
                {
                    CustomerId = c.CustomerId,
                    CustomerName = c.CustomerName + " " + c.CustomerSurname,
                    City = c.CustomerCity,
                    TotalOrders = c.Orders.Count(),
                    // İptal edilen siparişler harcama sayılmıyor
                    TotalSpent = c.Orders.Where(o => o.OrderStatus != "İptal Edildi").Sum(o => o.Quantity * o.UnitPrice),
                    LastOrderDate = c.Orders.Max(o => (DateTime?)o.OrderDate)
                })
                .ToList();
        }

        // Filtre kutularını (ülke ve şehir listeleri) doldurur, geçerli ülkeyi döner.
        // Adres çubuğundan olmayan bir ülke / şehir yazılırsa varsayılana düşüyor.
        private string PrepareFilters(string? country, ref string? city)
        {
            var countries = _context.Customers.Select(x => x.CustomerCountry).Distinct().ToList()
                // Sıralamayı bellekte yapıyorum ki İ, Ş, Ü gibi harfler Türkçe alfabeye göre doğru yere gelsin
                .OrderBy(x => x, StringComparer.CurrentCulture).ToList();

            if (string.IsNullOrEmpty(country) || !countries.Contains(country))
                country = countries.Contains("İtalya") ? "İtalya" : countries.FirstOrDefault() ?? "";

            var selectedCountry = country;
            var cities = _context.Customers
                .Where(x => x.CustomerCountry == selectedCountry)
                .Select(x => x.CustomerCity)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            if (!string.IsNullOrEmpty(city) && !cities.Contains(city))
                city = null;

            ViewBag.Countries = countries;
            ViewBag.Cities = cities;
            ViewBag.SelectedCountry = country;
            ViewBag.SelectedCity = city;
            ViewBag.FlagCode = CountryCoordinates.GetIsoCode(country);

            return country;
        }

        // Not: Skor hesaplamak için filtredeki bütün müşteriler gerekiyor (sıralama skora göre), o yüzden sayfalama
        // burada bellekte yapılıyor. Ekrana sadece o sayfanın 25 satırı basılıyor; eskiden binlerce satır tek sayfadaydı.
        private List<T> GetPage<T>(List<T> items, int page, string action, string country, string? city)
        {
            int totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var baseUrl = $"/CustomerLoyalty/{action}?country={Uri.EscapeDataString(country)}";
            if (!string.IsNullOrEmpty(city))
                baseUrl += $"&city={Uri.EscapeDataString(city)}";

            ViewBag.Pager = new PagerViewModel { CurrentPage = page, TotalPages = totalPages, BaseUrl = baseUrl };
            ViewBag.FirstRowNumber = (page - 1) * PageSize;

            return items.Skip((page - 1) * PageSize).Take(PageSize).ToList();
        }

        //Skor Metotları
        private static double RecencyScore(double days) => days switch
        {
            <= 30 => 100,
            <= 90 => 75,
            <= 180 => 50,
            <= 365 => 25,
            _ => 10
        };

        private static double FrequencyScore(double orders) => orders switch
        {
            >= 20 => 100,
            >= 10 => 80,
            >= 5 => 60,
            >= 2 => 40,
            1 => 20,
            _ => 10
        };

        private static double MonetaryScore(double spent) => spent switch
        {
            >= 5000 => 100,
            >= 3000 => 80,
            >= 1000 => 60,
            >= 500 => 40,
            >= 100 => 20,
            _ => 10
        };

        #endregion
    }
}
