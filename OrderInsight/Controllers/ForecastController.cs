using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using OrderInsight.Context;
using OrderInsight.Dtos.ForecastDtos;

namespace OrderInsight.Controllers
{
    public class ForecastController : Controller
    {
        private readonly OrderInsightContext _context;
        private readonly MLContext _mLContext;

        public ForecastController(OrderInsightContext context, MLContext mLContext)
        {
            _context = context;
            _mLContext = mLContext;
        }

        public IActionResult PaymentMethodForecast()
        {
            // Not: Önceden 2025 yılının verisiyle 2026'nın ilk 3 ayı tahmin ediliyordu (yıllar sabit yazılmıştı).
            // Şimdi bugüne göre çalışıyor: tamamlanmış son 36 ayın verisiyle içinde bulunduğumuz ay ve sonraki 2 ay tahmin ediliyor.
            // İçinde bulunduğumuz ayı eğitim verisine katmıyorum çünkü ay bitmediği için sayısı eksik, modeli yanıltır.
            // 12 ay yerine 36 ay kullanmamın sebebi mevsimsellik: tek yıllık veriyle model Ocak-Şubat düşüşünü göremiyor,
            // sadece "artıyor" deyip düz bir çizgi çekiyordu.
            const int monthCount = 36;
            const int horizon = 3;

            var firstForecastMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var startDate = firstForecastMonth.AddMonths(-monthCount);

            //Son 36 Ayın Verilerinin Çekilmesi
            // Not: Burada önce AsEnumerable() denip bütün siparişler belleğe alınıyor, gruplama C# tarafında yapılıyordu.
            // Gruplamayı veritabanına bıraktım, uygulamaya sadece (ay, ödeme yöntemi, adet) satırları geliyor.
            var monthlyPaymentData = _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate < firstForecastMonth)
                .GroupBy(o => new
                {
                    o.OrderDate.Year,
                    o.OrderDate.Month,
                    o.PaymentMethod
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    g.Key.PaymentMethod,
                    OrderCount = g.Count()
                })
                .ToList();

            var months = Enumerable.Range(0, monthCount).Select(i => startDate.AddMonths(i)).ToList();

            //Tahmin Sonuçlarını Tutacak Liste
            var forecasts = new List<Object>();

            //Her Ödeme Yöntemi İçin Ayrı Ayrı Model Oluşturulması
            foreach (var method in monthlyPaymentData.Select(x => x.PaymentMethod).Distinct().OrderBy(x => x))
            {
                // Hiç sipariş gelmeyen ay varsa seride o ay 0 olarak yer almalı, yoksa aylar kayar
                var methodData = months
                   .Select((month, index) => new PaymentForecastData
                   {
                       PaymentMethod = method,
                       MonthIndex = index + 1,
                       OrderCount = monthlyPaymentData
                           .Where(x => x.PaymentMethod == method && x.Year == month.Year && x.Month == month.Month)
                           .Select(x => x.OrderCount)
                           .FirstOrDefault()
                   }).ToList();

                var dataView = _mLContext.Data.LoadFromEnumerable(methodData);

                //Forecast Modeli
                // SSA (Singular Spectrum Analysis): seriyi trend + mevsimsellik + gürültü olarak ayırıp ileriye doğru uzatıyor.
                // windowSize: modelin tek seferde baktığı ay sayısı (yıllık döngüyü görsün diye 12), horizon: kaç ay ilerisi tahmin edilecek.
                var pipeline = _mLContext.Forecasting.ForecastBySsa(
                    outputColumnName: "ForecastedValues",
                    inputColumnName: nameof(PaymentForecastData.OrderCount),
                    windowSize: 12,
                    seriesLength: methodData.Count,
                    trainSize: methodData.Count,
                    horizon: horizon,
                    confidenceLevel: 0.95f
                    );

                var model = pipeline.Fit(dataView);

                var engine = model.CreateTimeSeriesEngine<PaymentForecastData, PaymentForecastPrediction>(_mLContext);

                var prediction = engine.Predict();

                //Bu Ay ve Sonraki 2 Ayın Tahminleri
                for (int i = 0; i < prediction.ForecastedValues.Length; i++)
                {
                    forecasts.Add(new
                    {
                        PaymentMethod = method,
                        Month = firstForecastMonth.AddMonths(i).ToString("MMMM yyyy"),
                        ForecastedCount = ToCount(prediction.ForecastedValues[i]),
                        // Serinin son 12 ayı içinde, tahmin edilen ayın bir yıl önceki karşılığı
                        LastYearCount = (int)methodData[monthCount - 12 + i].OrderCount
                    });
                }
            }

            ViewBag.TrainingPeriod = $"{months.First():MMMM yyyy} - {months.Last():MMMM yyyy}";
            return View(forecasts);
        }

        // Not: Bu sayfa önce sadece Almanya için yazılmıştı (ülke sorgunun içinde sabitti, yıllar da 2023-2025 / 2026 diye sabitti).
        // Ülke artık sayfadaki listeden seçiliyor; tarihler de bugüne göre kayan pencere:
        // tamamlanmış son 36 ay eğitim verisi, tahmin edilen dönem ise bu aydan başlayan 12 ay.
        public IActionResult CityForecast(string? country)
        {
            var countries = _context.Customers.Select(x => x.CustomerCountry).Distinct().ToList()
                // Sıralamayı bellekte yapıyorum ki İ, Ş, Ü gibi harfler Türkçe alfabeye göre doğru yere gelsin
                .OrderBy(x => x, StringComparer.CurrentCulture).ToList();

            // Adres çubuğundan olmayan bir ülke yazılırsa varsayılana düşsün
            if (string.IsNullOrEmpty(country) || !countries.Contains(country))
                country = countries.Contains("Almanya") ? "Almanya" : countries.FirstOrDefault() ?? "";

            ViewBag.Countries = countries;
            ViewBag.SelectedCountry = country;
            ViewBag.FlagCode = OrderInsight.Models.CountryCoordinates.GetIsoCode(country);

            const int monthCount = 36;
            const int horizon = 12;

            var firstForecastMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var startDate = firstForecastMonth.AddMonths(-monthCount);

            var cityOrderData = _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate < firstForecastMonth && o.Customer.CustomerCountry == country)
                .GroupBy(o => new
                {
                    o.Customer.CustomerCity,
                    o.OrderDate.Year,
                    o.OrderDate.Month
                })
                .Select(g => new
                {
                    City = g.Key.CustomerCity,
                    g.Key.Year,
                    g.Key.Month,
                    OrderCount = g.Count()
                })
                .ToList();

            var months = Enumerable.Range(0, monthCount).Select(i => startDate.AddMonths(i)).ToList();

            var forecasts = new List<object>();

            foreach (var city in cityOrderData.Select(x => x.City).Distinct().OrderBy(x => x))
            {
                var cityData = months
                    .Select((month, index) => new CityForecastData
                    {
                        City = city,
                        MonthIndex = index + 1,
                        OrderCount = cityOrderData
                            .Where(x => x.City == city && x.Year == month.Year && x.Month == month.Month)
                            .Select(x => x.OrderCount)
                            .FirstOrDefault()
                    }).ToList();

                var dataView = _mLContext.Data.LoadFromEnumerable(cityData);

                // Yıllık mevsimselliği yakalayabilsin diye pencere 12 ay
                var pipeline = _mLContext.Forecasting.ForecastBySsa(
                    outputColumnName: "ForecastedValues",
                    inputColumnName: nameof(CityForecastData.OrderCount),
                    windowSize: 12,
                    seriesLength: cityData.Count,
                    trainSize: cityData.Count,
                    horizon: horizon,
                    confidenceLevel: 0.95f
                    );

                var model = pipeline.Fit(dataView);
                var engine = model.CreateTimeSeriesEngine<CityForecastData, CityForecastPrediction>(_mLContext);
                var prediction = engine.Predict();

                var yearlyForecast = prediction.ForecastedValues.Sum(x => ToCount(x));

                // Serinin son 12 ayı "son yıl", ondan önceki 12 ayı "önceki yıl"
                var lastYearCount = (int)cityData.Skip(monthCount - 12).Sum(x => x.OrderCount);
                var previousYearCount = (int)cityData.Skip(monthCount - 24).Take(12).Sum(x => x.OrderCount);

                var diff = yearlyForecast - lastYearCount;
                double? growthRate = lastYearCount > 0
                    ? (diff / (double)lastYearCount) * 100.0
                    : (double?)null;

                forecasts.Add(new
                {
                    City = city,
                    PreviousYear = previousYearCount,
                    LastYear = lastYearCount,
                    ForecastedCount = yearlyForecast,
                    Diff = diff,
                    GrowthRate = growthRate
                });
            }

            // Tablo başlıklarında hangi dönemlerin karşılaştırıldığı yazsın
            ViewBag.PreviousYearLabel = $"{months[monthCount - 24]:MMM yyyy} - {months[monthCount - 13]:MMM yyyy}";
            ViewBag.LastYearLabel = $"{months[monthCount - 12]:MMM yyyy} - {months[monthCount - 1]:MMM yyyy}";
            ViewBag.ForecastLabel = $"{firstForecastMonth:MMM yyyy} - {firstForecastMonth.AddMonths(horizon - 1):MMM yyyy}";

            return View(forecasts);
        }

        // Not: Model bazen eksi ya da tanımsız (NaN) değer üretebiliyor, sipariş sayısı eksi olamayacağı için 0'a çekiyorum.
        private static int ToCount(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0)
                return 0;

            return (int)Math.Round(value);
        }
    }
}
