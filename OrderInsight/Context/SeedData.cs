using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Entities;

namespace OrderInsight.Context
{
    // Not: Proje "büyük veri" üzerine olduğu için tablolar boşken hiçbir sayfa anlamlı görünmüyor.
    // Bu sınıf uygulama ilk açıldığında örnek veriyi koddan üretiyor: kategoriler, ürünler, müşteriler,
    // yüz binlerce sipariş, değerlendirmeler ve mesajlar. Repoda SQL scripti ya da CSV dosyası tutmuyorum,
    // veri her makinede aynı tohum (seed) değeriyle yeniden üretiliyor.
    //
    // Dikkat ettiğim şey verinin "düz rastgele" olmaması:
    //  - Sipariş sayısı yıldan yıla artıyor, Kasım-Aralık aylarında yükseliyor, hafta sonu biraz daha fazla.
    //  - Ülkelerin ve kategorilerin payı zamanla değişiyor (haritadaki değişim oranları ve grafikler düz çizgi olmasın diye).
    //  - Ödeme yöntemlerinin payı zamanla kayıyor (tahminleme sayfasında bir trend yakalanabilsin diye).
    //  - Bazı müşteriler çok sipariş veriyor, bazıları bir süre sonra bırakıyor (sadakat skorları herkes için aynı çıkmasın diye).
    public static class SeedData
    {
        private const int BatchSize = 10000;
        private const double TrendDays = 1460; // Trend hesaplarında 4 yılı "1 birim" kabul ediyorum

        // Saatlere göre sipariş yoğunluğu (gece az, öğle arası ve akşam yoğun)
        private static readonly double[] HourWeights =
        {
            0.6, 0.3, 0.2, 0.15, 0.15, 0.25, 0.6, 1.2, 2.0, 2.8, 3.4, 3.8,
            4.4, 4.2, 3.6, 3.4, 3.6, 4.0, 4.6, 5.2, 5.6, 5.0, 3.4, 1.6
        };

        private static readonly double[] MonthWeights = { 0.90, 0.85, 0.95, 1.00, 1.05, 1.00, 0.90, 0.85, 1.00, 1.05, 1.30, 1.25 };

        // DayOfWeek sırasıyla: Pazar, Pazartesi, ... Cumartesi
        private static readonly double[] WeekdayWeights = { 1.15, 1.00, 0.97, 0.95, 0.97, 0.98, 1.10 };

        public static void Initialize(OrderInsightContext context, IConfiguration configuration, ILogger logger)
        {
            var settings = configuration.GetSection("SeedSettings").Get<SeedSettings>() ?? new SeedSettings();
            if (!settings.Enabled)
                return;

            // Not: Toplu ekleme yaparken EF'in her Add'de değişiklik taraması yapması işi çok yavaşlatıyor, o yüzden kapatıyorum.
            // İş bitince eski haline getiriyorum ki uygulamanın geri kalanı normal çalışsın.
            var autoDetect = context.ChangeTracker.AutoDetectChangesEnabled;
            context.ChangeTracker.AutoDetectChangesEnabled = false;
            context.Database.SetCommandTimeout(300);

            try
            {
                var now = DateTime.Now;

                if (!context.Categories.Any())
                    SeedCategoriesAndProducts(context, settings, logger);

                if (!context.Customers.Any())
                    SeedCustomers(context, settings, logger);

                FixCustomerGenders(context, logger);

                if (!context.Orders.Any())
                {
                    // İlk kurulum: 3 yıl öncesinin 1 Ocak'ından şu ana kadar sipariş üret
                    var start = new DateTime(now.Year - 3, 1, 1);
                    logger.LogInformation("Örnek siparişler üretiliyor ({Count} adet). Bu işlem ilk açılışta bir kez yapılır, lütfen bekleyin...", settings.OrderCount);
                    GenerateOrders(context, settings, logger, start, start, now, scale: null);
                }
                else
                {
                    // Veri zaten var: son siparişten bugüne kadar olan boşluğu tamamla.
                    // Böylece projeyi haftalar sonra açsam bile "bugünkü siparişler" kartları boş kalmıyor.
                    TopUpOrders(context, settings, logger, now);
                }

                if (!context.Messages.Any())
                    SeedMessages(context, settings, now);
            }
            finally
            {
                context.ChangeTracker.Clear();
                context.ChangeTracker.AutoDetectChangesEnabled = autoDetect;
                context.Database.SetCommandTimeout(null);
            }
        }

        #region Kategoriler ve Ürünler
        private static void SeedCategoriesAndProducts(OrderInsightContext context, SeedSettings settings, ILogger logger)
        {
            var random = new Random(1001);

            var categories = SeedCatalog.Categories.Select(x => new Category { CategoryName = x.Name }).ToList();
            context.Categories.AddRange(categories);
            context.SaveChanges();

            // Not: Ürün adı = marka + ürün tipi + varyant. Bütün kombinasyonları çıkarıp karıştırıyorum,
            // sonra ayardaki ürün sayısı kadarını alıyorum. Böylece aynı isimde iki ürün oluşmuyor.
            var combinations = new List<(int CategoryIndex, string Brand, SeedCatalog.ProductTypeInfo Type, string Variant)>();
            for (int c = 0; c < SeedCatalog.Categories.Length; c++)
            {
                var info = SeedCatalog.Categories[c];
                foreach (var type in info.Types)
                    foreach (var brand in info.Brands)
                        foreach (var variant in info.Variants)
                            combinations.Add((c, brand, type, variant));
            }

            Shuffle(combinations, random);
            var productCount = Math.Min(settings.ProductCount, combinations.Count);
            var products = new List<Product>(productCount);

            foreach (var item in combinations.Take(productCount))
            {
                var price = item.Type.MinPrice + random.NextDouble() * (item.Type.MaxPrice - item.Type.MinPrice);
                price = Math.Floor(price) + 0.99; // 49.99 gibi "etiket fiyatı" görünsün

                // Ürünlerin çoğunda stok bol, küçük bir kısmında kritik seviyede (dashboard'daki "kritik stok" listesi için)
                var stockRoll = random.NextDouble();
                int stock = stockRoll < 0.03 ? random.Next(0, 10) : stockRoll < 0.15 ? random.Next(10, 40) : random.Next(40, 500);

                products.Add(new Product
                {
                    ProductName = $"{item.Brand} {item.Type.Name} {item.Variant}",
                    ProductDescription = $"{item.Brand} markasının {item.Type.Name.ToLower(new CultureInfo("tr-TR"))} modeli, {item.Variant} seçeneği.",
                    UnitPrice = Math.Round(price, 2),
                    StockQuantity = stock,
                    CategoryId = categories[item.CategoryIndex].CategoryId,
                    CountryOfOrigin = Pick(SeedCatalog.OriginCountries, random),
                    ProductImageUrl = $"/html/assets/images/ecommerce/{random.Next(1, 9)}.png"
                });
            }

            BulkInsert(context, products, "ürün", logger);
        }
        #endregion

        #region Müşteriler
        private static void SeedCustomers(OrderInsightContext context, SeedSettings settings, ILogger logger)
        {
            var random = new Random(2002);
            var countries = SeedCatalog.Countries;
            var countryWeights = countries.Select(x => x.Weight).ToArray();
            var customers = new List<Customer>(settings.CustomerCount);

            for (int i = 0; i < settings.CustomerCount; i++)
            {
                var country = countries[PickWeighted(countryWeights, random)];

                // Listedeki ilk şehirler büyük şehirler, onlara biraz daha fazla müşteri düşsün
                var cityWeights = country.Cities.Select((_, index) => 1.0 / (1 + index * 0.35)).ToArray();
                var city = country.Cities[PickWeighted(cityWeights, random)];

                // Önce cinsiyet seçiliyor, isim ve fotoğraf ona göre geliyor
                var gender = random.NextDouble() < 0.5 ? SeedCatalog.Female : SeedCatalog.Male;
                var name = Pick(gender == SeedCatalog.Female ? country.FemaleNames : country.MaleNames, random);
                var surname = Pick(country.LastNames, random);

                // Bazı dillerde kadınların soyadı ek alıyor (Bulgarca: Ivanov -> Ivanova)
                if (gender == SeedCatalog.Female && !string.IsNullOrEmpty(country.FemaleSurnameSuffix))
                    surname += country.FemaleSurnameSuffix;

                customers.Add(new Customer
                {
                    CustomerName = name,
                    CustomerSurname = surname,
                    // Mail adresinde Türkçe/aksanlı karakter olmasın diye sadeleştiriyorum, sona numara ekleyip tekil yapıyorum
                    CustomerEmail = $"{ToAscii(name)}.{ToAscii(surname)}{i + 1}@example.com",
                    CustomerPhone = $"{country.PhoneCode} {random.Next(200, 999)} {random.Next(100, 999)} {random.Next(10, 99)} {random.Next(10, 99)}",
                    CustomerGender = gender,
                    CustomerImageUrl = SeedCatalog.GetAvatarUrl(gender, random.Next(0, 1000)),
                    CustomerCountry = country.Name,
                    CustomerCity = city,
                    CustomerDistrict = Pick(SeedCatalog.Districts, random),
                    CustomerAddress = $"{Pick(country.Streets, random)} No: {random.Next(1, 180)}",
                    CustomerDescription = random.NextDouble() < 0.7 ? Pick(SeedCatalog.CustomerDescriptions, random) : null
                });
            }

            BulkInsert(context, customers, "müşteri", logger);
        }
        #endregion

        // Not: Cinsiyet alanı sonradan eklendi. Daha önce oluşturulmuş veritabanlarında müşterilerin cinsiyeti boş,
        // fotoğrafları da isimden bağımsız rastgele seçilmişti (kadın ismine erkek fotoğrafı olabiliyordu).
        // Cinsiyeti boş olan müşteri varsa isimden cinsiyeti bulup hem alanı hem fotoğrafı düzeltiyorum. Bir kez çalışıyor.
        private static void FixCustomerGenders(OrderInsightContext context, ILogger logger)
        {
            int fixedCount = 0;

            while (true)
            {
                var batch = context.Customers
                    .Where(x => x.CustomerGender == null || x.CustomerGender == "")
                    .OrderBy(x => x.CustomerId)
                    .Take(5000)
                    .ToList();

                if (batch.Count == 0)
                    break;

                foreach (var customer in batch)
                {
                    customer.CustomerGender = SeedCatalog.GuessGender(customer.CustomerCountry, customer.CustomerName);
                    customer.CustomerImageUrl = SeedCatalog.GetAvatarUrl(customer.CustomerGender, customer.CustomerId);

                    var suffix = SeedCatalog.Countries.FirstOrDefault(x => x.Name == customer.CustomerCountry)?.FemaleSurnameSuffix;
                    if (customer.CustomerGender == SeedCatalog.Female && !string.IsNullOrEmpty(suffix) && !customer.CustomerSurname.EndsWith(suffix))
                        customer.CustomerSurname += suffix;
                }

                // AutoDetectChanges kapalı olduğu için değişen kayıtları EF'e elle bildiriyorum
                context.Customers.UpdateRange(batch);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                fixedCount += batch.Count;
            }

            if (fixedCount > 0)
                logger.LogInformation("{Count} müşterinin cinsiyet bilgisi ve profil fotoğrafı ismine göre düzeltildi.", fixedCount);
        }

        #region Siparişler ve Değerlendirmeler
        private static void TopUpOrders(OrderInsightContext context, SeedSettings settings, ILogger logger, DateTime now)
        {
            var firstOrderDate = context.Orders.Min(x => x.OrderDate);
            var lastOrderDate = context.Orders.Max(x => x.OrderDate);

            // Son siparişin üzerinden 1 saat bile geçmediyse uğraşmaya gerek yok
            if ((now - lastOrderDate).TotalHours < 1)
                return;

            // Not: Günlük sipariş hacmini mevcut veriden çıkarıyorum. Son 28 tam günde kaç sipariş gelmiş, ona bakıp
            // aynı tempoda devam ettiriyorum. Yoksa ayarlardaki sipariş sayısı sonradan değiştirilmişse eski veriyle yeni veri uyumsuz olurdu.
            var windowEnd = lastOrderDate.Date;
            var windowStart = windowEnd.AddDays(-28);
            var recentCount = context.Orders.Count(x => x.OrderDate >= windowStart && x.OrderDate < windowEnd);

            double expectedBase = 0;
            for (var day = windowStart; day < windowEnd; day = day.AddDays(1))
                expectedBase += DailyBase(day, firstOrderDate.Date);

            double? scale = recentCount > 0 && expectedBase > 0 ? recentCount / expectedBase : null;

            logger.LogInformation("Son sipariş {Last:dd.MM.yyyy HH:mm} tarihli. Bugüne kadar olan günler için sipariş üretiliyor...", lastOrderDate);
            GenerateOrders(context, settings, logger, firstOrderDate.Date, lastOrderDate.AddSeconds(1), now, scale);
        }

        private struct OrderRow
        {
            public DateTime Date;
            public int CustomerId;
            public int ProductId;
            public int Quantity;
            public double UnitPrice;
            public byte Payment;
            public byte Status;
            public sbyte Note;
        }

        private struct ReviewRow
        {
            public DateTime Date;
            public int CustomerId;
            public int ProductId;
        }

        // rangeStart: trendlerin başladığı gün (ilk siparişin günü)
        // from - to : bu çağrıda sipariş üretilecek zaman aralığı
        private static void GenerateOrders(OrderInsightContext context, SeedSettings settings, ILogger logger,
            DateTime rangeStart, DateTime from, DateTime to, double? scale)
        {
            if (to <= from)
                return;

            var random = new Random(3003 + from.DayOfYear * 31 + from.Year);
            var rangeDays = Math.Max(30, (to - rangeStart).TotalDays);

            #region Hazırlık: müşteri ve ürün listelerini veritabanından al
            // Not: Id'leri ezbere 1'den başlatmak yerine veritabanından okuyorum.
            // Çünkü silinen kayıtlar olabilir ya da Id'ler 1'den başlamıyor olabilir.
            var customerList = context.Customers
                .Select(x => new { x.CustomerId, x.CustomerCountry })
                .ToList();

            var productList = context.Products
                .Select(x => new { x.ProductId, x.UnitPrice, CategoryName = x.Category.CategoryName })
                .ToList();

            var productPrices = productList.ToDictionary(x => x.ProductId, x => x.UnitPrice);

            if (customerList.Count == 0 || productList.Count == 0)
                return;

            // Müşterileri ülkelere göre grupla. Listede olmayan bir ülke varsa (elle eklenmiş müşteri) "diğer" gibi davranıyor.
            var countryNames = customerList.Select(x => x.CustomerCountry).Distinct().ToList();
            var countryInfos = countryNames.Select(name => SeedCatalog.Countries.FirstOrDefault(x => x.Name == name)).ToList();
            var customersByCountry = new CustomerPool[countryNames.Count];
            for (int i = 0; i < countryNames.Count; i++)
            {
                var ids = customerList.Where(x => x.CustomerCountry == countryNames[i]).Select(x => x.CustomerId).ToArray();
                customersByCountry[i] = new CustomerPool(ids, rangeDays);
            }

            // Ürünleri kategorilere göre grupla
            var categoryNames = productList.Select(x => x.CategoryName).Distinct().ToList();
            var categoryInfos = categoryNames.Select(name => SeedCatalog.Categories.FirstOrDefault(x => x.Name == name)).ToList();
            var productsByCategory = new ProductPool[categoryNames.Count];
            for (int i = 0; i < categoryNames.Count; i++)
            {
                var ids = productList.Where(x => x.CategoryName == categoryNames[i]).Select(x => x.ProductId).ToArray();
                productsByCategory[i] = new ProductPool(ids);
            }
            #endregion

            #region Günlük hacim katsayısı
            // scale verilmediyse (ilk kurulum) toplam sipariş sayısı ayardaki sayıya denk gelecek şekilde hesaplıyorum
            if (scale == null)
            {
                double totalBase = 0;
                for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
                    totalBase += DailyBase(day, rangeStart) * DayFraction(day, from, to);

                scale = totalBase > 0 ? settings.OrderCount / totalBase : 0;
            }

            // Tamamlanan siparişlerin küçük bir kısmına değerlendirme yazılsın (ayardaki oranla)
            var reviewChance = settings.OrderCount > 0 ? Math.Min(1.0, settings.ReviewCount / (settings.OrderCount * 0.8)) : 0;
            #endregion

            var orders = new List<OrderRow>();
            var reviews = new List<ReviewRow>();
            var countryWeights = new double[countryNames.Count];
            var categoryWeights = new double[categoryNames.Count];
            var paymentWeights = new double[SeedCatalog.PaymentMethods.Length];

            // Not: Değerlendirmeler siparişten 2-14 gün sonra yazılıyor. Boşluk doldurma sırasında (top-up) bu aralıktan
            // hemen önce verilmiş siparişlerin değerlendirmeleri de bu döneme düşebilir, onları da hesaba katıyorum.
            // Yoksa uygulama her gün açıldığında yeni değerlendirme neredeyse hiç oluşmuyordu.
            var lookback = from.AddDays(-14);
            var earlierOrders = context.Orders
                .Where(x => x.OrderDate >= lookback && x.OrderDate < from && x.OrderStatus == "Tamamlandı")
                .Select(x => new { x.OrderDate, x.CustomerId, x.ProductId })
                .ToList();

            foreach (var order in earlierOrders)
            {
                if (random.NextDouble() >= reviewChance)
                    continue;

                var reviewDate = order.OrderDate.AddDays(2 + random.NextDouble() * 12);
                if (reviewDate >= from && reviewDate < to)
                    reviews.Add(new ReviewRow { Date = reviewDate, CustomerId = order.CustomerId, ProductId = order.ProductId });
            }

            for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            {
                var fraction = DayFraction(day, from, to);
                if (fraction <= 0)
                    continue;

                // t: trendin neresindeyiz (0 = başlangıç, 1 = 4 yıl sonrası)
                var t = (day - rangeStart).TotalDays / TrendDays;
                var dayIndex = (day - rangeStart).TotalDays;

                var expected = scale.Value * DailyBase(day, rangeStart) * fraction;
                var orderCount = (int)Math.Round(expected * (0.92 + random.NextDouble() * 0.16));

                // Bu güne özel ağırlıklar (ülke, kategori ve ödeme yöntemi payları zamanla kayıyor)
                for (int i = 0; i < countryWeights.Length; i++)
                {
                    var info = countryInfos[i];
                    countryWeights[i] = info == null ? 1 : info.Weight * Math.Max(0.2, 1 + info.Growth * (t - 0.5) * 2);
                }

                for (int i = 0; i < categoryWeights.Length; i++)
                {
                    var info = categoryInfos[i];
                    categoryWeights[i] = info == null ? 2 : info.Weight * Math.Max(0.2, 1 + info.Growth * (t - 0.5) * 2);
                }

                // Sıra: Kredi Kartı, Banka Kartı, PayPal, Google Pay, Havale / EFT
                var tt = Math.Min(1.2, Math.Max(0, t));
                paymentWeights[0] = 0.42 - 0.09 * tt;
                paymentWeights[1] = 0.22 - 0.02 * tt;
                paymentWeights[2] = 0.16 + 0.01 * tt;
                paymentWeights[3] = 0.08 + 0.12 * tt;
                paymentWeights[4] = 0.12 - 0.02 * tt;

                for (int n = 0; n < orderCount; n++)
                {
                    var date = PickTimeInDay(day, from, to, random);
                    var customerId = customersByCountry[PickWeighted(countryWeights, random)].Pick(dayIndex, random);
                    var productId = productsByCategory[PickWeighted(categoryWeights, random)].Pick(random);
                    var status = PickStatus((to - date).TotalDays, random);

                    orders.Add(new OrderRow
                    {
                        Date = date,
                        CustomerId = customerId,
                        ProductId = productId,
                        Quantity = PickQuantity(random),
                        UnitPrice = PriceAt(productPrices[productId], (to - date).TotalDays),
                        Payment = (byte)PickWeighted(paymentWeights, random),
                        Status = status,
                        Note = random.NextDouble() < 0.08 ? (sbyte)random.Next(SeedCatalog.OrderNotes.Length) : (sbyte)-1
                    });

                    // Status 0 = Tamamlandı. Değerlendirme, siparişten birkaç gün sonra yazılmış olsun.
                    if (status == 0 && random.NextDouble() < reviewChance)
                    {
                        var reviewDate = date.AddDays(2 + random.NextDouble() * 12);
                        if (reviewDate < to)
                            reviews.Add(new ReviewRow { Date = reviewDate, CustomerId = customerId, ProductId = productId });
                    }
                }
            }

            // Not: Tarihe göre sıralayıp öyle ekliyorum ki OrderId büyüdükçe tarih de ilerlesin
            // (listeleme sayfaları ve "son eklenen" sorguları Id'ye göre sıralıyor).
            orders.Sort((a, b) => a.Date.CompareTo(b.Date));
            reviews.Sort((a, b) => a.Date.CompareTo(b.Date));

            BulkInsert(context, orders.Select(x => new Order
            {
                OrderDate = x.Date,
                CustomerId = x.CustomerId,
                ProductId = x.ProductId,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice,
                PaymentMethod = SeedCatalog.PaymentMethods[x.Payment],
                OrderStatus = SeedCatalog.OrderStatuses[x.Status],
                OrderNotes = x.Note >= 0 ? SeedCatalog.OrderNotes[x.Note] : ""
            }), "sipariş", logger, orders.Count);

            var reviewRandom = new Random(4004 + from.DayOfYear);
            BulkInsert(context, reviews.Select(x => CreateReview(x, reviewRandom)), "değerlendirme", logger, reviews.Count);
        }

        private static Review CreateReview(ReviewRow row, Random random)
        {
            // Puanların çoğu yüksek olsun, gerçek sitelerdeki dağılıma benzesin
            var roll = random.NextDouble();
            byte rating = roll < 0.45 ? (byte)5 : roll < 0.73 ? (byte)4 : roll < 0.85 ? (byte)3 : roll < 0.93 ? (byte)2 : (byte)1;

            string sentiment;
            string text;
            if (rating >= 4)
            {
                sentiment = "Olumlu";
                text = Pick(SeedCatalog.PositiveReviews, random);
            }
            else if (rating == 3)
            {
                sentiment = "Nötr";
                text = Pick(SeedCatalog.NeutralReviews, random);
            }
            else
            {
                sentiment = "Olumsuz";
                text = Pick(SeedCatalog.NegativeReviews, random);
            }

            return new Review
            {
                CustomerId = row.CustomerId,
                ProductId = row.ProductId,
                PurchaseType = Pick(SeedCatalog.PurchaseTypes, random),
                Rating = rating,
                Sentiment = sentiment,
                ReviewText = text,
                ReviewDate = row.Date
            };
        }

        // Bir günün "normal" sipariş hacmi: genel büyüme x mevsim x haftanın günü
        private static double DailyBase(DateTime day, DateTime rangeStart)
        {
            var t = (day - rangeStart).TotalDays / TrendDays;
            var trend = 0.7 + 0.6 * t;
            return Math.Max(0.3, trend) * MonthWeights[day.Month - 1] * WeekdayWeights[(int)day.DayOfWeek];
        }

        // Günün ne kadarı [from, to] aralığına düşüyor? (saat yoğunluklarına göre ağırlıklı)
        // Örnek: bugün saat 14:00 ise bugünün siparişlerinin hepsi değil, 14:00'e kadar olan kısmı üretilmeli.
        private static double DayFraction(DateTime day, DateTime from, DateTime to)
        {
            var dayEnd = day.AddDays(1);
            if (from <= day && to >= dayEnd)
                return 1;

            double inside = 0, total = 0;
            for (int hour = 0; hour < 24; hour++)
            {
                total += HourWeights[hour];
                var hourStart = day.AddHours(hour);
                var hourEnd = hourStart.AddHours(1);
                var overlapStart = hourStart > from ? hourStart : from;
                var overlapEnd = hourEnd < to ? hourEnd : to;
                if (overlapEnd > overlapStart)
                    inside += HourWeights[hour] * (overlapEnd - overlapStart).TotalHours;
            }

            return inside / total;
        }

        private static DateTime PickTimeInDay(DateTime day, DateTime from, DateTime to, Random random)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var hour = PickWeighted(HourWeights, random);
                var candidate = day.AddHours(hour).AddSeconds(random.Next(0, 3600));
                if (candidate >= from && candidate <= to)
                    return candidate;
            }

            // Aralık çok darsa (ör. gece yarısından hemen sonra) aralığın içinden düz rastgele seç
            var windowStart = day > from ? day : from;
            var windowEnd = day.AddDays(1) < to ? day.AddDays(1) : to;
            return windowStart.AddSeconds(random.NextDouble() * Math.Max(1, (windowEnd - windowStart).TotalSeconds - 1));
        }

        // Not: Siparişin durumu yaşına bağlı. Bugünkü siparişlerin çoğu beklemede/hazırlanıyor,
        // birkaç günlükler kargoda, eski siparişlerin büyük kısmı tamamlanmış oluyor.
        // Dönen değer SeedCatalog.OrderStatuses dizisindeki sıra (0 Tamamlandı, 1 İptal, 2 Kargoda, 3 Hazırlanıyor, 4 Beklemede).
        private static readonly double[] StatusToday = { 0.03, 0.05, 0.12, 0.45, 0.35 };
        private static readonly double[] StatusFewDays = { 0.15, 0.07, 0.50, 0.25, 0.03 };
        private static readonly double[] StatusThisWeek = { 0.60, 0.08, 0.30, 0.02, 0.00 };
        private static readonly double[] StatusOld = { 0.80, 0.085, 0.06, 0.04, 0.015 };

        private static byte PickStatus(double ageInDays, Random random)
        {
            var weights = ageInDays < 1 ? StatusToday : ageInDays < 3 ? StatusFewDays : ageInDays < 7 ? StatusThisWeek : StatusOld;
            return (byte)PickWeighted(weights, random);
        }

        // Not: Siparişte "sipariş anındaki fiyat" tutuluyor. Geçmiş siparişler bugünkü fiyatla aynı olmasın diye
        // eskiye gittikçe fiyatı yılda yaklaşık %4 düşürüyorum (fiyatlar zamanla artmış gibi).
        private static double PriceAt(double currentPrice, double ageInDays)
        {
            var factor = Math.Max(0.80, 1 - 0.04 * (ageInDays / 365.0));
            return Math.Round(currentPrice * factor, 2);
        }

        private static int PickQuantity(Random random)
        {
            var roll = random.NextDouble();
            if (roll < 0.60) return 1;
            if (roll < 0.82) return 2;
            if (roll < 0.92) return 3;
            if (roll < 0.98) return random.Next(4, 6);
            return random.Next(6, 11);
        }

        // Bir ülkedeki müşteriler ve her birinin "alışveriş alışkanlığı".
        // Alışkanlığı müşteri Id'sinden türetiyorum ki uygulama her açıldığında aynı müşteri aynı karakterde olsun
        // (çok sipariş veren müşteri sonraki günlerde de çok sipariş vermeye devam etsin).
        private class CustomerPool
        {
            private readonly int[] _ids;
            private readonly double[] _cumulative;
            private readonly double[] _joinDay;
            private readonly double[] _leaveDay;

            public CustomerPool(int[] ids, double rangeDays)
            {
                _ids = ids;
                _cumulative = new double[ids.Length];
                _joinDay = new double[ids.Length];
                _leaveDay = new double[ids.Length];

                double sum = 0;
                for (int i = 0; i < ids.Length; i++)
                {
                    var random = new Random(unchecked(ids[i] * 73856093) ^ 0x5bd1e995);

                    // Ağırlık: çoğu müşteri az, az sayıda müşteri çok sipariş veriyor (log-normal dağılım)
                    // Uç değerler çok abartı çıkmasın diye sınırlıyorum (yoksa tek müşteri binlerce sipariş verebiliyor)
                    var weight = Math.Exp(Math.Clamp(NextGaussian(random), -2.5, 1.5));

                    // Müşterilerin %40'ı en baştan beri var, kalanı zaman içinde katılıyor
                    _joinDay[i] = random.NextDouble() < 0.40 ? 0 : random.NextDouble() * rangeDays * 0.97;

                    // Müşterilerin %35'i bir süre sonra alışverişi bırakıyor
                    _leaveDay[i] = random.NextDouble() < 0.35
                        ? _joinDay[i] + 20 - Math.Log(1 - random.NextDouble()) * 280
                        : double.MaxValue;

                    sum += weight;
                    _cumulative[i] = sum;
                }
            }

            public int Pick(double dayIndex, Random random)
            {
                int index = 0;
                for (int attempt = 0; attempt < 25; attempt++)
                {
                    index = Search(_cumulative, random.NextDouble() * _cumulative[^1]);
                    if (dayIndex >= _joinDay[index] && dayIndex <= _leaveDay[index])
                        break;
                }

                return _ids[index];
            }
        }

        // Bir kategorideki ürünler. Bazı ürünler diğerlerinden daha popüler.
        private class ProductPool
        {
            private readonly int[] _ids;
            private readonly double[] _cumulative;

            public ProductPool(int[] ids)
            {
                _ids = ids;
                _cumulative = new double[ids.Length];

                double sum = 0;
                for (int i = 0; i < ids.Length; i++)
                {
                    var random = new Random(unchecked(ids[i] * 19349663) ^ 0x2545f491);
                    sum += Math.Exp(NextGaussian(random) * 0.9);
                    _cumulative[i] = sum;
                }
            }

            public int Pick(Random random)
            {
                return _ids[Search(_cumulative, random.NextDouble() * _cumulative[^1])];
            }
        }
        #endregion

        #region Mesajlar
        private static void SeedMessages(OrderInsightContext context, SeedSettings settings, DateTime now)
        {
            var random = new Random(5005);
            var customerIds = context.Customers.OrderBy(x => x.CustomerId).Select(x => x.CustomerId).Take(5000).ToList();
            if (customerIds.Count == 0)
                return;

            var messages = new List<Message>(settings.MessageCount);
            for (int i = 0; i < settings.MessageCount; i++)
            {
                // Mesajların küçük bir kısmı toksik içerik olarak etiketli gelsin (mesaj listesindeki "Durum" sütunu için)
                bool toxic = random.NextDouble() < 0.06;
                var template = toxic ? Pick(SeedCatalog.ToxicMessages, random) : Pick(SeedCatalog.Messages, random);

                messages.Add(new Message
                {
                    CustomerId = customerIds[random.Next(customerIds.Count)],
                    MessageSubject = template.Subject,
                    MessageText = template.Text,
                    SentimentLabel = toxic ? "Toksik İçerik" : "Uygun İçerik",
                    CreatedDate = now.AddMinutes(-random.Next(30, 60 * 24 * 60))
                });
            }

            messages.Sort((a, b) => a.CreatedDate.CompareTo(b.CreatedDate));
            context.Messages.AddRange(messages);
            context.SaveChanges();
            context.ChangeTracker.Clear();
        }
        #endregion

        #region Yardımcı Metotlar
        // Not: Yüz binlerce kaydı tek SaveChanges ile göndermek hem belleği şişiriyor hem de zaman aşımına düşebiliyor.
        // O yüzden 10.000'lik paketler halinde ekleyip her paketten sonra ChangeTracker'ı temizliyorum.
        private static void BulkInsert<T>(OrderInsightContext context, IEnumerable<T> items, string name, ILogger logger, int? total = null) where T : class
        {
            var batch = new List<T>(BatchSize);
            int inserted = 0;

            foreach (var item in items)
            {
                batch.Add(item);
                if (batch.Count == BatchSize)
                {
                    inserted += SaveBatch(context, batch);
                    if (inserted % 50000 == 0)
                        logger.LogInformation("{Inserted} / {Total} {Name} eklendi...", inserted, total, name);
                }
            }

            if (batch.Count > 0)
                inserted += SaveBatch(context, batch);

            logger.LogInformation("Toplam {Inserted} {Name} eklendi.", inserted, name);
        }

        private static int SaveBatch<T>(OrderInsightContext context, List<T> batch) where T : class
        {
            var count = batch.Count;
            context.Set<T>().AddRange(batch);
            context.SaveChanges();
            context.ChangeTracker.Clear();
            batch.Clear();
            return count;
        }

        private static T Pick<T>(T[] items, Random random) => items[random.Next(items.Length)];

        // Ağırlıklara göre rastgele bir index seçer (ağırlığı büyük olanın seçilme ihtimali daha yüksek)
        private static int PickWeighted(double[] weights, Random random)
        {
            double total = 0;
            for (int i = 0; i < weights.Length; i++)
                total += weights[i];

            var roll = random.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0)
                    return i;
            }

            return weights.Length - 1;
        }

        // Kümülatif toplam dizisinde ikili arama (on binlerce müşteri içinden ağırlıklı seçim için)
        private static int Search(double[] cumulative, double value)
        {
            int index = Array.BinarySearch(cumulative, value);
            if (index < 0)
                index = ~index;

            return Math.Min(index, cumulative.Length - 1);
        }

        // Normal dağılımlı rastgele sayı (Box-Muller yöntemi)
        private static double NextGaussian(Random random)
        {
            var u1 = 1.0 - random.NextDouble();
            var u2 = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // "Müller" -> "muller", "Yıldız" -> "yildiz" (mail adresi üretirken kullanıyorum)
        private static string ToAscii(string text)
        {
            text = text.ToLowerInvariant()
                .Replace("ı", "i").Replace("ł", "l").Replace("đ", "d").Replace("ß", "ss").Replace("ø", "o")
                .Replace(" ", "").Replace("'", "");

            var normalized = text.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();
            foreach (var ch in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && ch < 128)
                    builder.Append(ch);
            }

            return builder.ToString();
        }
        #endregion
    }
}
