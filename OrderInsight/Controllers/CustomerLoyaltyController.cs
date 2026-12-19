using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;
using OrderInsight.Context;
using OrderInsight.Dtos.LoyaltyDtos;
using OrderInsight.Dtos.LoyaltyMLDtos;
using OrderInsight.Entities;

namespace OrderInsight.Controllers
{
    public class CustomerLoyaltyController : Controller
    {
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

        public IActionResult ItalyLoyaltyScore()
        {
            var loyaltScores = GetLoyaltyCustomers()
                .Select(c => new
                {
                    CustomerName = c.CustomerName + " " + c.CustomerSurname,
                    TotalOrders = c.Orders.Count(),
                    TotalSpent = c.Orders.Sum(o => o.Quantity * o.Product.UnitPrice),
                    LastOrderDate = c.Orders.Max(o => (DateTime?)o.OrderDate)
                })
                .AsEnumerable()
                .Select(x =>
                {
                    var daySinceLastOrder = (x.LastOrderDate.HasValue)
                        ? (DateTime.Now - x.LastOrderDate.Value).TotalDays
                        : double.MaxValue;

                    // RFM: Recency (ne kadar yakın zamanda), Frequency (ne sıklıkta), Monetary (ne kadar harcamış)
                    double loyaltyScore = (RecencyScore(daySinceLastOrder) * 0.4) + (FrequencyScore(x.TotalOrders) * 0.3) + (MonetaryScore(x.TotalSpent) * 0.3);

                    return new LoyaltyScoreDto
                    {
                        CustomerName = x.CustomerName,
                        TotalOrders = x.TotalOrders,
                        TotalSpent = Math.Round(x.TotalSpent, 2),
                        LastOrderDate = x.LastOrderDate,
                        LoyaltyScore = Math.Round(loyaltyScore, 2)
                    };
                }).OrderByDescending(x => x.LoyaltyScore).ToList();

            return View(loyaltScores);
        }

        public IActionResult ItalyLoyaltyScoreWithML()
        {
            //İtalya'daki Belli Şehirlerin Müşteri Özetleri
            // Not: Önceden Include ile müşterilerin bütün siparişleri ve ürünleri belleğe çekilip toplamlar C# tarafında alınıyordu.
            // Toplamları (sipariş sayısı, harcama, son tarih) veritabanına hesaplatıyorum, uygulamaya müşteri başına tek satır geliyor.
            var data = GetLoyaltyCustomers()
              .Select(c => new
              {
                  CustomerName = c.CustomerName + " " + c.CustomerSurname,
                  TotalOrders = c.Orders.Count(),
                  TotalSpent = c.Orders.Sum(o => o.Quantity * o.Product.UnitPrice),
                  LastOrderDate = c.Orders.Max(o => (DateTime?)o.OrderDate)
              })
              .AsEnumerable()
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

            // Eğitecek veri yoksa model kurulamaz, boş tabloyla sayfayı açıyorum
            if (data.Count < 10)
                return View(new List<ResultLoyaltyScoreMLDto>());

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
            }).OrderByDescending(x => x.PredictedLoyaltyScore).ToList();

            return View(results);
        }

        //Sadakat Analizi Yapılan Müşteriler (İtalya'daki belli şehirler)
        // Not: Bu filtre iki metotta ayrı ayrı yazılıydı ve ilkinde parantez eksikti:
        //   ülke == "İtalya" && şehir == "Parma" || şehir == "Bologna" || ...
        // && işlemi || işleminden önce çalıştığı için ülke şartı sadece Parma'ya uygulanıyordu.
        // Şehirleri paranteze alıp filtreyi tek bir metoda topladım, iki sayfa da aynı müşteri listesini kullanıyor.
        private IQueryable<Customer> GetLoyaltyCustomers()
        {
            return _context.Customers
                .Where(c => c.CustomerCountry == "İtalya" &&
                (c.CustomerCity == "Parma" ||
                 c.CustomerCity == "Bologna" ||
                 c.CustomerCity == "Como" ||
                 c.CustomerCity == "Siena" ||
                 c.CustomerCity == "Verona" ||
                 c.CustomerCity == "Bergamo" ||
                 c.CustomerCity == "Bari" ||
                 c.CustomerCity == "Venedik"));
        }

        //Yardımcı Skor Metotlarının Hazırlanması
        // Not: İlk metotta bu switch'lerin aynısı metodun içinde bir kez daha yazılmıştı, iki metot da artık bunları kullanıyor.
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
    }
}
