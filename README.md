# OrderInsight - Büyük Veri Üzerinde Sipariş Analitiği, Görselleştirme ve Tahminleme

Yarım milyon siparişlik bir e-ticaret veri seti üzerinde çalışan analitik paneli. Siparişleri, müşterileri ve ürünleri grafiklerle özetliyor; **ML.NET** ile gelecek ayların sipariş sayısını tahmin ediyor, müşterilerin sadakat skorunu hesaplıyor ve **OpenAI** ile tek tek müşterilerin alışveriş ve yorum alışkanlıklarını yorumluyor.

Projeyi **ASP.NET Core 8 MVC**, **Entity Framework Core**, **ASP.NET Core Identity**, **ML.NET** ve **Chart.js / ApexCharts / Leaflet** ile geliştirdim.

> *An analytics dashboard running on a dataset of half a million e-commerce orders. It visualises orders, customers and products, forecasts upcoming order volumes with ML.NET (SSA time series), scores customer loyalty with an RFM model and a FastTree regression, and uses OpenAI to interpret individual customers' shopping and review behaviour. The panel is protected with ASP.NET Core Identity. Built with ASP.NET Core 8 MVC, EF Core, ML.NET, Chart.js, ApexCharts and Leaflet.*

---

## İçindekiler

- [Proje hakkında](#proje-hakkında)
- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Klasör yapısı](#klasör-yapısı)
- [Veri nereden geliyor](#veri-nereden-geliyor)
- [Kurulum](#kurulum)
- [Testler](#testler)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Büyük veriyle çalışırken dikkat ettiklerim](#büyük-veriyle-çalışırken-dikkat-ettiklerim)

---

## Proje hakkında

OrderInsight'ı, küçük tablolarda fark edilmeyen sorunların veri büyüyünce nasıl ortaya çıktığını görmek için geliştirdim. On satırlık bir tabloda `ToList()` deyip gruplamayı C# tarafında yapmak sorun çıkarmıyor; aynı kod 500.000 satırda sayfayı saniyelerce bekletiyor. Projede her sorguyu "bu iş veritabanında mı yapılıyor, yoksa veri önce belleğe mi çekiliyor" diye tek tek gözden geçirdim.

İkinci hedefim, veriyi sadece listelemek yerine ondan bir sonuç çıkarmaktı: hangi ülkede satışlar artıyor, hangi müşteri kaybedilmek üzere, önümüzdeki ay hangi ödeme yöntemi ne kadar kullanılacak.

Kodun içinde bol yorum satırı var. Bunlar projeyi geliştirirken aldığım notlar: bir şeyin neden öyle yapıldığını, nerede hata bulduğumu ve nasıl düzelttiğimi yazdım. Bir sorunu sonradan çözdüysem notta önceki halini de yazdım.

Uygulama ilk açılışta veritabanını kendisi oluşturuyor ve örnek veriyi üretiyor: 12 kategori, 2.400 ürün, 13 ülkeden 25.000 müşteri (isim, cinsiyet ve profil fotoğrafı birbiriyle uyumlu), yaklaşık 500.000 sipariş, 10.000 civarında değerlendirme ve 150 mesaj.

## Özellikler

### Dashboard
- **Sipariş durumu kartları:** Hazırlanan, iptal edilen, kargodaki ve tamamlanan siparişlerin oranı; geçen ayın bir önceki aya göre değişimiyle birlikte.
- **Günün özeti:** Bugünkü sipariş sayısı (dünün aynı saatiyle karşılaştırmalı), son 7 günün iptal oranı, tamamlanma oranı ve bugünkü ciro.
- **Son 6 ayın satış grafiği:** Tamamlanan, iptal edilen ve kargodaki siparişler ay ay (Chart.js).
- **Ülke haritası:** Her ülke için son 12 ay ile önceki 12 ayın karşılaştırması; artış yeşil, düşüş kırmızı nokta (Leaflet). Bu sorgu EF yerine ADO.NET ile, parametreli ham SQL olarak yazılı.
- Son değerlendirmeler, stoğu kritik ürünler, ülkelere göre sipariş dağılımı ve bugünün son siparişleri.
- Üst menüdeki bildirimler ve "son 7 günün sipariş durumu" listesi de veritabanından geliyor.

### İstatistikler
- **Sayısal:** Kategori, ürün, müşteri, sipariş, ülke ve şehir sayıları; bu ayın ve bu yılın sipariş sayısı; ortalama fiyat ve stok.
- **Metinsel:** En çok sipariş gelen ülke ve şehir, en çok ve en az satan ürün, en aktif müşteri, en popüler ödeme yöntemi, en çok iptal edilen ürün gibi 16 kart.

### Tahminleme (ML.NET)
- **Ödeme yöntemleri:** Tamamlanmış son 36 ayın aylık sipariş sayılarıyla, içinde bulunulan ay ve sonraki iki ay için her ödeme yönteminin sipariş sayısı tahmin ediliyor (SSA zaman serisi modeli). Tahminin yanında geçen yılın aynı ayı da gösteriliyor.
- **Şehir tahminleri:** Seçilen ülkenin şehirleri için gelecek 12 ayın sipariş tahmini, önceki iki 12 aylık dönemle ve değişim oranıyla birlikte.

Tahminler sabit yıllara bağlı değil; sayfa hangi gün açılırsa o güne göre hesaplanıyor.

### Müşteri analitiği
- Toplam, aktif (son 3 ay) ve pasif (son 6 ay) müşteri sayıları; kartların altındaki mini grafikler son 12 ayın gerçek verisi.
- Yıllara göre en çok satan 5 kategori (ApexCharts) ve bugün en çok sipariş alan kategoriler.
- Şehirlere göre siparişler, en aktif müşteri ve şehir, en popüler ödeme yöntemi.

### Sadakat skoru
- **RFM skoru:** Seçilen ülke ve şehirdeki müşteriler için son alışveriş tarihi (Recency), sipariş sayısı (Frequency) ve toplam harcamaya (Monetary) göre 0-100 arası skor. Üstte sadık, potansiyel ve kaybedilme riski olan müşteri sayıları özetleniyor.
- **ML ile sadakat tahmini:** Aynı skoru R, F, M değerlerinden öğrenen bir FastTree regresyon modeli. Veri %80 eğitim, %20 test olarak ayrılıyor; sayfada modelin test verisindeki R² değeri ve ortalama hatası gösteriliyor.

### Yapay zeka ile bireysel müşteri analizi (OpenAI)
- **Sipariş analizi:** Müşterinin son 20 siparişi OpenAI'a gönderiliyor; müşteri profili, ürün tercihleri, zaman bazlı alışveriş davranışı, harcama alışkanlığı, sadakat eğilimi ve pazarlama önerileri altı ayrı kartta gösteriliyor.
- **Yorum analizi:** Müşterinin son 10 değerlendirmesinden duygu, ton ve beklenti analizi.
- Üretilen analiz veritabanında saklanıyor; sayfa tekrar açıldığında OpenAI'a yeniden istek atılmıyor. "Analizi Yenile" ile yeniden üretilebiliyor.
- Modelden gelen html sayfaya basılmadan önce script ve olay özniteliklerinden temizleniyor.
- Analize gönderilen veri sayfanın altında tablo olarak da görünüyor. Anahtar tanımlı değilse istek atılmıyor, sayfa bilgi mesajıyla açılıyor.

### Mesajlar ve toksiklik kontrolü (Hugging Face)
- Yeni mesaj kaydedilirken metin önce İngilizceye çevriliyor, ardından toksiklik modelinden geçiriliyor ve "Uygun İçerik" ya da "Toksik İçerik" olarak etiketleniyor.
- Mesajlar ve değerlendirmeler listeden modal pencerede açılıyor (AJAX).

### Yönetim
- Kategori, ürün, müşteri, sipariş, değerlendirme ve mesaj için ekleme, güncelleme, silme.
- Büyük listelerde sayfalama veritabanında yapılıyor; müşteri listesinde ad, e-posta, şehir ve ülkeye göre arama var.
- Siparişe, verildiği andaki birim fiyat yazılıyor; ürünün fiyatı sonradan değişse de eski siparişlerin tutarı değişmiyor.
- Sipariş, değerlendirme ve mesaj formlarında ürün ve müşteri aramalı kutudan seçiliyor (yazdıkça eşleşen kayıtlar geliyor).
- Müşterilerin cinsiyeti tutuluyor; görsel girilmezse cinsiyete uygun hazır bir profil fotoğrafı atanıyor.
- Geçersiz bir ürün ya da müşteri gönderilirse kayıt yapılmıyor, hata mesajı gösteriliyor. Siparişi olan ürün ve müşteri, içinde ürün olan kategori silinemiyor.

### Giriş, roller ve güvenlik
- **Kimlik (ASP.NET Core Identity):** Bütün sayfalar giriş istiyor. Kullanıcı adı ya da e-posta ile giriş, "beni hatırla", çıkış, şifre değiştirme.
- **Roller:** *Yönetici* her şeyi yapabiliyor; *İzleyici* yalnızca görüntüleyebiliyor. Ekleme, güncelleme, silme, kullanıcı yönetimi ve yapay zeka analizi üretme yöneticiye açık. İzleyicide bu butonlar gizleniyor, adres elle yazılsa da sunucu izin vermiyor.
- **Kullanıcı yönetimi:** Kullanıcı ekleme, rol değiştirme, şifre belirleme, kilitli hesabı açma ve silme. Sistemdeki son yönetici silinemiyor ve rolü düşürülemiyor.
- **İlk kurulum:** Repoda hazır kullanıcı ya da varsayılan şifre yok. Sistemde kullanıcı yokken açılan kayıt sayfasından ilk yönetici oluşturuluyor; sonrasında yeni kullanıcıyı yalnızca bir yönetici ekleyebiliyor.
- **E-posta doğrulama ve şifre sıfırlama (MailKit):** Mail sunucusu ayarlandıysa yeni kullanıcıya doğrulama bağlantısı gidiyor ve doğrulamadan giriş yapamıyor; "Şifremi unuttum" sayfası tek kullanımlık sıfırlama bağlantısı gönderiyor. Mail ayarı yoksa kullanıcılar doğrulanmış sayılıyor ve şifreyi yönetici belirliyor.
- Beş hatalı denemede hesap beş dakika kilitleniyor. Girişten sonraki yönlendirme yalnızca site içi adreslere yapılıyor.
- Veri değiştiren bütün istekler POST ve sahte istek (CSRF) belirteciyle korunuyor; silme işlemleri onay soruyor.

## Kullanılan teknolojiler

| Teknoloji | Kullanım amacı |
|---|---|
| ASP.NET Core 8 MVC | Uygulamanın tamamı; sayfa parçaları ViewComponent olarak ayrılmış |
| Entity Framework Core 8 (SQL Server) | Veri erişimi, Code First, migration |
| ASP.NET Core Identity | Kullanıcı kaydı, giriş, roller, hesap kilitleme, doğrulama ve sıfırlama kodları |
| MailKit | Doğrulama ve şifre sıfırlama e-postaları |
| xUnit | Birim testleri |
| IMemoryCache | Ağır istatistik sorgularının sonuçlarını kısa süreli saklama |
| ADO.NET | Haritadaki ülke karşılaştırması (parametreli ham SQL) |
| ML.NET TimeSeries (SSA) | Ödeme yöntemi ve şehir bazlı sipariş tahmini |
| ML.NET FastTree | Sadakat skoru için regresyon modeli |
| OpenAI Chat Completions API | Müşterinin sipariş ve yorumlarının yorumlanması |
| Hugging Face Inference API | Mesajlarda çeviri ve toksiklik kontrolü |
| Chart.js, ApexCharts | Grafikler |
| Leaflet + OpenStreetMap | Ülke haritası |
| Bootstrap 4, jQuery | Arayüz |

## Klasör yapısı

```
├── OrderInsight
│   ├── Context            # OrderInsightContext, SeedData (veri üretimi), SeedCatalog (ülke, isim, ürün listeleri), SeedSettings
│   ├── Controllers        # Dashboard, Statistics, Forecast, CustomerAnalytics, CustomerLoyalty, CustomerDetail,
│   │                      # CustomerReview, Category, Product, Customer, Order, Review, Message,
│   │                      # Login, Register, User, Account
│   ├── Services           # OpenAIService, MailService, LoyaltyScoreCalculator, HtmlCleaner, Identity hata mesajları
│   ├── ViewComponents     # Dashboard, müşteri analitiği, müşteri detayı ve üst menü parçaları (her biri kendi verisini çekiyor)
│   ├── Entities           # Category, Product, Customer, Order, Review, Message, CustomerAnalysis, AppUser, AppRole
│   ├── Dtos, Models       # Grafik, tahmin ve sadakat ekranlarının veri sınıfları
│   ├── Migrations         # Veritabanı şeması
│   ├── Views              # Sayfalar ve Shared/Components altında component görünümleri
│   └── wwwroot            # Arayüz şablonunun css, js ve görselleri
├── OrderInsight.Tests     # Birim testleri: sadakat skoru, html temizleme, örnek veri listeleri, sayfalama
└── docs/screenshots       # Ekran görüntüleri
```

## Veri nereden geliyor

Repoda SQL scripti ya da veri dosyası yok. Örnek veriyi `Context/SeedData.cs` üretiyor ve her makinede aynı veri oluşuyor. Tahmin ve analiz sayfalarının anlamlı sonuç vermesi için veriyi düz rastgele üretmedim:

- Sipariş sayısı yıldan yıla artıyor, Kasım ve Aralık aylarında yükseliyor, hafta sonları biraz daha fazla.
- Ülkelerin ve kategorilerin payı zaman içinde değişiyor; bazı ülkelerde satışlar artarken bazılarında düşüyor.
- Ödeme yöntemlerinin payı yıllar içinde kayıyor (ör. mobil ödeme artıyor).
- Müşterilerin bir kısmı çok sık alışveriş yapıyor, bir kısmı bir süre sonra bırakıyor; sadakat skorları bu yüzden herkes için farklı çıkıyor.
- Siparişin durumu yaşına bağlı: bugünkü siparişlerin çoğu beklemede ya da hazırlanıyor, eski siparişlerin çoğu tamamlanmış.
- Eski siparişlerin birim fiyatı bugünkü fiyattan biraz düşük (fiyatlar zamanla artmış gibi).

Veri "bugüne" kadar üretiliyor. Uygulama sonraki günlerde tekrar açıldığında son siparişten o ana kadar olan boşluk aynı tempoda tamamlanıyor; böylece "bugünkü siparişler" gibi kartlar hiçbir zaman boş kalmıyor.

Kayıt sayıları `appsettings.json` içindeki `SeedSettings` bölümünden değiştirilebilir. `Enabled` değeri `false` yapılırsa hiç veri üretilmez.

## Kurulum

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server veya SQL Server LocalDB (Visual Studio ile geliyor)

### 1. Veritabanı

Ayrıca bir şey yapmaya gerek yok. Uygulama ilk açılışta veritabanını oluşturuyor, migration'ı uyguluyor ve tablolar boşsa örnek veriyi üretiyor.

İlk açılış, yüz binlerce kayıt eklendiği için makineye göre bir-iki dakika sürebilir; ilerleme konsola yazılıyor. Sonraki açılışlar hemen başlıyor.

Bağlantı cümlesi `OrderInsight/appsettings.json` içinde ve LocalDB'ye göre ayarlı. Farklı bir sunucu kullanıyorsanız `ConnectionStrings:DefaultConnection` değerini düzenleyin.

### 2. Çalıştırma

Visual Studio'da `OrderInsight.sln` dosyasını açıp `OrderInsight` profiliyle çalıştırın ya da:

```bash
dotnet run --project OrderInsight --launch-profile OrderInsight
```

Uygulama `https://localhost:7242` adresinde açılıyor.

### 3. İlk kullanıcı

Uygulama ilk açıldığında kayıt sayfasına yönlendiriyor. Buradan oluşturulan ilk kullanıcı yönetici oluyor. Şifre en az 8 karakter olmalı ve büyük harf, küçük harf, rakam ve özel karakter içermeli. Sonraki kullanıcılar menüdeki "Kullanıcılar" sayfasından, rolü seçilerek ekleniyor.

### 4. İsteğe bağlı: mail sunucusu

E-posta doğrulama ve "şifremi unuttum" için bir SMTP sunucusu gerekiyor. Ayarlar User Secrets içinde:

```bash
dotnet user-secrets set "MailSettings:Host" "smtp.gmail.com" --project OrderInsight
dotnet user-secrets set "MailSettings:Port" "587" --project OrderInsight
dotnet user-secrets set "MailSettings:UserName" "adresiniz@gmail.com" --project OrderInsight
dotnet user-secrets set "MailSettings:Password" "uygulama-sifresi" --project OrderInsight
dotnet user-secrets set "MailSettings:From" "adresiniz@gmail.com" --project OrderInsight
```

Bu ayarlar girilmezse uygulama mail gerektirmeden çalışır.

### 5. İsteğe bağlı: yapay zeka anahtarları

Bireysel müşteri analizi OpenAI, mesajlardaki toksiklik kontrolü Hugging Face kullanıyor. Anahtarlar güvenlik için repoda değil, **User Secrets** içinde tutuluyor:

```bash
dotnet user-secrets set "OpenAI:ApiKey" "openai-anahtariniz" --project OrderInsight
dotnet user-secrets set "HuggingFace:ApiKey" "huggingface-anahtariniz" --project OrderInsight
```

Anahtarlar girilmezse bu iki özellik bilgi mesajı gösterir (mesajlar "Analiz Edilmedi" olarak kaydedilir); uygulamanın geri kalanı çalışır. Kullanılan OpenAI modeli `appsettings.json` içindeki `OpenAI:Model` değerinden değiştirilebilir.

## Testler

```bash
dotnet test
```

`OrderInsight.Tests` projesinde 58 birim testi var. Sadakat skorunun eşik değerleri (30 gün, 5 sipariş, 1000 € gibi sınırların iki yanı), yapay zekadan gelen html'in temizlenmesi, örnek veri listelerinin tutarlılığı (isim, cinsiyet ve fotoğraf eşleşmesi dahil) ve sayfalama adresleri test ediliyor.

## Ekran görüntüleri

### Giriş
![Giriş](docs/screenshots/ss0.png)

### Dashboard
![Dashboard](docs/screenshots/ss1.png)

### Değerlendirmeler, kritik stok ve ülke dağılımı
![Dashboard kartları](docs/screenshots/ss2.png)

### Bugünün siparişleri
![Bugünün siparişleri](docs/screenshots/ss3.png)

### Müşteri analitiği
![Müşteri analitiği](docs/screenshots/ss4.png)

### Ödeme yöntemi tahminleri
![Ödeme yöntemi tahminleri](docs/screenshots/ss5.png)

### Şehir bazlı sipariş tahminleri
![Şehir tahminleri](docs/screenshots/ss6.png)

### Sadakat skoru (RFM)
![Sadakat skoru](docs/screenshots/ss7.png)

### ML.NET ile sadakat tahmini
![ML sadakat tahmini](docs/screenshots/ss8.png)

### Sayısal istatistikler
![Sayısal istatistikler](docs/screenshots/ss9.png)

### Metinsel istatistikler
![Metinsel istatistikler](docs/screenshots/ss10.png)

### Sipariş listesi
![Sipariş listesi](docs/screenshots/ss11.png)

### Bireysel müşteri analizi
![Bireysel müşteri analizi](docs/screenshots/ss12.png)

### Mesajlar ve toksiklik etiketi
![Mesajlar](docs/screenshots/ss13.png)

### Müşteri listesi
![Müşteri listesi](docs/screenshots/ss14.png)

### Aramalı ürün ve müşteri seçimi
![Sipariş formu](docs/screenshots/ss15.png)

### Kullanıcılar ve roller
![Kullanıcılar](docs/screenshots/ss16.png)

## Büyük veriyle çalışırken dikkat ettiklerim

- **Gruplama veritabanında yapılmalı.** `Include(...).AsEnumerable().GroupBy(...)` yazınca bütün siparişler ürün ve kategorileriyle belleğe geliyor. `GroupBy` sorgunun içinde kalınca uygulamaya sadece özet satırlar geliyor. Müşteri analitiği sayfasının açılma süresi bu değişiklikle belirgin şekilde kısaldı.
- **Tarih filtresi aralıkla verilmeli.** `OrderDate.Year == 2026` her satır için yıl hesaplatıyor ve index kullanılamıyor; `OrderDate >= başlangıç && OrderDate < bitiş` index'i kullanıyor. Bu yüzden `OrderDate` alanına index ekledim.
- **`x.OrderDate == today` saatli kayıtları kaçırır.** Sadece saati 00:00:00 olan siparişleri sayar. "Bugün" her zaman gün başı ile ertesi gün başı arasındaki aralık olmalı.
- **Ada göre değil Id'ye göre gruplanmalı.** "En aktif müşteri" ad-soyada göre bulununca adaş müşteriler tek kişi gibi toplanıyordu.
- **Sayfalama şart.** `Skip/Take` SQL tarafında çalışıyor; ilişkili tablolar da sadece o sayfadaki kayıtlar için birleştiriliyor.
- **Bölme işlemlerinde sıfır kontrolü.** Dün hiç sipariş yoksa ya da tablo boşsa oran hesapları hata fırlatıp bütün sayfayı düşürebiliyor.
- **Toplu ekleme paket paket yapılmalı.** Yarım milyon kaydı tek `SaveChanges` ile göndermek yerine 10.000'lik paketlerle ekleyip her paketten sonra `ChangeTracker`'ı temizliyorum.
- **Pahalı sorgunun sonucu saklanmalı.** Metinsel istatistikler ve müşteri analitiği her açılışta yüz binlerce satırı grupluyordu; sonuçları 5 dakikalığına bellekte tutuyorum. Anlık olması gereken dashboard kartlarını önbelleğe almadım.
- **Tutar, değişebilen bir değerden hesaplanmamalı.** Sipariş tutarı ürünün güncel fiyatından hesaplanınca fiyat güncellemesi geçmiş ciroyu da değiştiriyordu; sipariş anındaki fiyatı siparişte saklıyorum.
- **Hesaplama kodu ayrı durursa test edilebilir.** Sadakat skoru kuralları controller'ın içindeyken test yazmak için veritabanı ve web isteği gerekiyordu; ayrı bir sınıfa alınca sınır değerlerin hepsi birkaç satırlık testlerle doğrulanabildi.
- **Doğrusal model her veriye uymaz.** Sadakat skoru basamaklı bir kuralla hesaplandığı için doğrusal regresyon 100'lük skalada 260 gibi tahminler üretiyordu; karar ağacı tabanlı FastTree ile test verisinde R² 0,99'un üzerine çıktı.
- **Zaman serisinde mevsimsellik için yeterli geçmiş gerekir.** 12 aylık veriyle model sadece "artıyor" diyebiliyordu; 36 ay verince Ocak-Şubat düşüşünü de yakaladı.
