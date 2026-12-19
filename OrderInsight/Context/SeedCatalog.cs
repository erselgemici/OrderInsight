namespace OrderInsight.Context
{
    // Not: Örnek veriyi üretirken kullandığım sabit listeler burada duruyor (ülkeler, şehirler, isimler, ürün tipleri...).
    // SeedData.cs çok uzamasın diye "ne üretilecek" kısmını buraya, "nasıl üretilecek" kısmını SeedData'ya ayırdım.
    public static class SeedCatalog
    {
        public class CountryInfo
        {
            public string Name { get; set; }
            public string PhoneCode { get; set; }
            public double Weight { get; set; }      // Toplam sipariş içindeki yaklaşık payı
            public double Growth { get; set; }      // Yıllar içinde payı artıyor mu azalıyor mu (haritadaki değişim oranı farklı çıksın diye)
            public string[] Cities { get; set; }
            // Not: İsimleri kadın / erkek diye ayrı tutuyorum. Müşterinin cinsiyeti ve profil fotoğrafı isme göre seçiliyor;
            // önceden isim ve fotoğraf birbirinden bağımsız rastgele seçildiği için kadın ismine erkek fotoğrafı denk gelebiliyordu.
            public string[] MaleNames { get; set; }
            public string[] FemaleNames { get; set; }
            public string[] LastNames { get; set; }
            public string? FemaleSurnameSuffix { get; set; }   // Kadın soyadlarına eklenen ek (varsa)
            public string[] Streets { get; set; }
        }

        public class ProductTypeInfo
        {
            public string Name { get; set; }
            public double MinPrice { get; set; }
            public double MaxPrice { get; set; }

            public ProductTypeInfo(string name, double minPrice, double maxPrice)
            {
                Name = name;
                MinPrice = minPrice;
                MaxPrice = maxPrice;
            }
        }

        public class CategoryInfo
        {
            public string Name { get; set; }
            public double Weight { get; set; }
            public double Growth { get; set; }
            public string[] Brands { get; set; }
            public string[] Variants { get; set; }
            public ProductTypeInfo[] Types { get; set; }
        }

        private static string[] L(string values) => values.Split(',');

        // Not: Ülke adları Türkçe çünkü haritadaki koordinat sözlüğü (Models/CountryCoordinates) Türkçe adlarla eşleşiyor.
        public static readonly CountryInfo[] Countries =
        {
            new CountryInfo { Name = "Almanya", PhoneCode = "+49", Weight = 16, Growth = 0.10,
                Cities = L("Berlin,Hamburg,Münih,Köln,Frankfurt,Stuttgart,Düsseldorf,Dortmund,Leipzig,Bremen"),
                MaleNames = L("Lukas,Leon,Felix,Jonas,Paul,Maximilian,Tim,Niklas,Jan,Moritz"),
                FemaleNames = L("Anna,Lena,Marie,Sophie,Laura,Julia,Hannah,Lea,Emma,Clara"),
                LastNames = L("Müller,Schmidt,Schneider,Fischer,Weber,Meyer,Wagner,Becker,Schulz,Hoffmann,Koch,Richter,Klein,Wolf,Neumann,Schwarz,Braun,Krüger,Hartmann,Lange"),
                Streets = L("Hauptstraße,Bahnhofstraße,Gartenstraße,Schulstraße,Lindenweg,Bergstraße") },

            new CountryInfo { Name = "Türkiye", PhoneCode = "+90", Weight = 14, Growth = 0.45,
                Cities = L("İstanbul,Ankara,İzmir,Bursa,Antalya,Adana,Konya,Gaziantep,Kayseri,Eskişehir"),
                MaleNames = L("Ahmet,Mehmet,Emre,Burak,Can,Kerem,Oğuz,Tolga,Hakan,Onur"),
                FemaleNames = L("Ayşe,Fatma,Zeynep,Elif,Selin,Ece,Merve,Seda,Yasemin,Gizem"),
                LastNames = L("Yılmaz,Kaya,Demir,Şahin,Çelik,Yıldız,Aydın,Öztürk,Arslan,Doğan,Kılıç,Aslan,Çetin,Kara,Koç,Kurt,Özdemir,Polat,Güneş,Aksoy"),
                Streets = L("Atatürk Caddesi,Cumhuriyet Caddesi,İstiklal Sokak,Gül Sokak,Lale Sokak,Bahar Sokak") },

            new CountryInfo { Name = "Fransa", PhoneCode = "+33", Weight = 13, Growth = -0.05,
                Cities = L("Paris,Marsilya,Lyon,Toulouse,Nice,Nantes,Strazburg,Bordeaux,Lille"),
                MaleNames = L("Lucas,Hugo,Louis,Jules,Arthur,Nathan,Théo,Paul,Antoine,Maxime"),
                FemaleNames = L("Léa,Chloé,Camille,Manon,Emma,Inès,Sarah,Julie,Clara,Zoé"),
                LastNames = L("Martin,Bernard,Dubois,Thomas,Robert,Richard,Petit,Durand,Leroy,Moreau,Simon,Laurent,Lefebvre,Michel,Garcia,Roux,Fournier,Girard,Bonnet,Lambert"),
                Streets = L("Rue de la Paix,Rue Victor Hugo,Avenue de la République,Rue des Fleurs,Rue du Moulin,Rue Pasteur") },

            new CountryInfo { Name = "İtalya", PhoneCode = "+39", Weight = 12, Growth = 0.20,
                Cities = L("Roma,Milano,Napoli,Torino,Floransa,Parma,Bologna,Como,Siena,Verona,Bergamo,Bari,Venedik"),
                MaleNames = L("Luca,Marco,Matteo,Alessandro,Lorenzo,Andrea,Davide,Simone,Federico,Riccardo"),
                FemaleNames = L("Giulia,Sofia,Chiara,Francesca,Martina,Sara,Elena,Alice,Giorgia,Valentina"),
                LastNames = L("Rossi,Russo,Ferrari,Esposito,Bianchi,Romano,Colombo,Ricci,Marino,Greco,Bruno,Gallo,Conti,De Luca,Costa,Giordano,Mancini,Rizzo,Lombardi,Moretti"),
                Streets = L("Via Roma,Via Garibaldi,Via Dante,Via Mazzini,Corso Italia,Via Verdi") },

            new CountryInfo { Name = "İspanya", PhoneCode = "+34", Weight = 10, Growth = 0.30,
                Cities = L("Madrid,Barselona,Valensiya,Sevilla,Zaragoza,Malaga,Bilbao"),
                MaleNames = L("Pablo,Hugo,Daniel,Alejandro,Adrián,Javier,Diego,Carlos,Sergio,Álvaro"),
                FemaleNames = L("Lucía,María,Paula,Sara,Carmen,Laura,Marta,Elena,Irene,Claudia"),
                LastNames = L("García,Fernández,González,Rodríguez,López,Martínez,Sánchez,Pérez,Gómez,Martín,Jiménez,Ruiz,Hernández,Díaz,Moreno,Álvarez,Romero,Navarro,Torres,Domínguez"),
                Streets = L("Calle Mayor,Calle Real,Calle del Sol,Avenida de la Constitución,Calle Nueva,Calle San Juan") },

            new CountryInfo { Name = "Hollanda", PhoneCode = "+31", Weight = 8, Growth = 0.05,
                Cities = L("Amsterdam,Rotterdam,Lahey,Utrecht,Eindhoven,Groningen"),
                MaleNames = L("Daan,Sem,Lucas,Finn,Bram,Thijs,Lars,Jesse,Ruben,Stijn"),
                FemaleNames = L("Emma,Sophie,Julia,Lotte,Sanne,Anna,Eva,Fleur,Lisa,Noor"),
                LastNames = L("de Jong,Jansen,de Vries,van den Berg,van Dijk,Bakker,Janssen,Visser,Smit,Meijer,de Boer,Mulder,de Groot,Bos,Vos,Peters,Hendriks,van Leeuwen,Dekker,Brouwer"),
                Streets = L("Kerkstraat,Dorpsstraat,Schoolstraat,Molenweg,Stationsweg,Julianastraat") },

            new CountryInfo { Name = "Polonya", PhoneCode = "+48", Weight = 7, Growth = 0.60,
                Cities = L("Varşova,Krakov,Lodz,Wroclaw,Poznan,Gdansk"),
                MaleNames = L("Jakub,Antoni,Szymon,Jan,Filip,Kacper,Michał,Wojciech,Mateusz,Piotr"),
                FemaleNames = L("Zuzanna,Julia,Maja,Zofia,Hanna,Lena,Alicja,Maria,Oliwia,Natalia"),
                LastNames = L("Nowak,Kowalski,Wiśniewski,Wójcik,Kowalczyk,Kamiński,Lewandowski,Zieliński,Szymański,Woźniak,Dąbrowski,Kozłowski,Jankowski,Mazur,Kwiatkowski,Krawczyk,Piotrowski,Grabowski,Pawłowski,Michalski"),
                Streets = L("ulica Polna,ulica Leśna,ulica Słoneczna,ulica Krótka,ulica Szkolna,ulica Ogrodowa") },

            new CountryInfo { Name = "Belçika", PhoneCode = "+32", Weight = 5, Growth = -0.15,
                Cities = L("Brüksel,Anvers,Gent,Brugge,Liège"),
                MaleNames = L("Noah,Louis,Arthur,Lucas,Liam,Victor,Jules,Mathis,Thomas,Simon"),
                FemaleNames = L("Emma,Louise,Olivia,Marie,Elise,Charlotte,Camille,Julie,Laura,Amélie"),
                LastNames = L("Peeters,Janssens,Maes,Jacobs,Mertens,Willems,Claes,Goossens,Wouters,De Smet,Dubois,Lambert,Dupont,Martin,Simon,Leclercq,Laurent,Desmet,Hermans,Michiels"),
                Streets = L("Kerkstraat,Stationsstraat,Rue de l'Église,Nieuwstraat,Rue du Centre,Schoolstraat") },

            new CountryInfo { Name = "Avusturya", PhoneCode = "+43", Weight = 5, Growth = 0.00,
                Cities = L("Viyana,Graz,Linz,Salzburg,Innsbruck"),
                MaleNames = L("Lukas,Tobias,David,Florian,Simon,Fabian,Michael,Stefan,Daniel,Philipp"),
                FemaleNames = L("Anna,Lena,Sarah,Katharina,Laura,Julia,Lisa,Hannah,Magdalena,Johanna"),
                LastNames = L("Gruber,Huber,Bauer,Wagner,Müller,Pichler,Steiner,Moser,Mayer,Hofer,Leitner,Berger,Fuchs,Eder,Fischer,Schmid,Winkler,Weber,Schwarz,Maier"),
                Streets = L("Hauptstraße,Kirchengasse,Bahnhofstraße,Schulgasse,Feldgasse,Wiener Straße") },

            new CountryInfo { Name = "Macaristan", PhoneCode = "+36", Weight = 3, Growth = 0.25,
                Cities = L("Budapeşte,Debrecen,Szeged,Pécs,Győr"),
                MaleNames = L("Bence,Máté,Levente,Dávid,Ádám,Balázs,Dániel,Gergő,Péter,Tamás"),
                FemaleNames = L("Anna,Hanna,Zsófia,Luca,Emma,Réka,Nóra,Eszter,Lilla,Dóra"),
                LastNames = L("Nagy,Kovács,Tóth,Szabó,Horváth,Varga,Kiss,Molnár,Németh,Farkas,Balogh,Papp,Takács,Juhász,Lakatos,Mészáros,Oláh,Simon,Rácz,Fekete"),
                Streets = L("Kossuth utca,Petőfi utca,Rákóczi utca,Fő utca,Ady Endre utca,Dózsa György út") },

            new CountryInfo { Name = "Bulgaristan", PhoneCode = "+359", FemaleSurnameSuffix = "a", Weight = 3, Growth = 0.40,
                Cities = L("Sofya,Filibe,Varna,Burgaz"),
                MaleNames = L("Georgi,Ivan,Dimitar,Nikolay,Petar,Aleksandar,Martin,Stefan,Hristo,Boris"),
                FemaleNames = L("Maria,Elena,Viktoria,Gergana,Yoana,Desislava,Teodora,Kalina,Ralitsa,Simona"),
                LastNames = L("Ivanov,Georgiev,Dimitrov,Petrov,Nikolov,Hristov,Stoyanov,Todorov,Iliev,Angelov,Kolev,Marinov,Popov,Vasilev,Atanasov,Yordanov,Mihaylov,Kostov,Stefanov,Dimov"),
                Streets = L("ulitsa Vitosha,ulitsa Rakovski,ulitsa Hristo Botev,ulitsa Vasil Levski,ulitsa Shipka,bulevard Bulgaria") },

            new CountryInfo { Name = "Sırbistan", PhoneCode = "+381", Weight = 2, Growth = -0.25,
                Cities = L("Belgrad,Novi Sad,Niş,Kragujevac"),
                MaleNames = L("Luka,Stefan,Nikola,Marko,Lazar,Filip,Aleksa,Vuk,Nemanja,Uroš"),
                FemaleNames = L("Milica,Ana,Jovana,Teodora,Sara,Katarina,Marija,Jelena,Tamara,Ivana"),
                LastNames = L("Jovanović,Petrović,Nikolić,Marković,Đorđević,Stojanović,Ilić,Stanković,Pavlović,Milošević,Popović,Kostić,Simić,Lazić,Ristić,Tomić,Živković,Savić,Mitrović,Todorović"),
                Streets = L("Ulica Kralja Petra,Ulica Svetog Save,Ulica Vuka Karadžića,Njegoševa ulica,Bulevar Oslobođenja,Ulica Cara Dušana") },

            new CountryInfo { Name = "Slovakya", PhoneCode = "+421", Weight = 2, Growth = 0.15,
                Cities = L("Bratislava,Košice,Prešov,Žilina"),
                MaleNames = L("Jakub,Samuel,Adam,Michal,Martin,Tomáš,Lukáš,Peter,Matej,Filip"),
                FemaleNames = L("Sofia,Nina,Ema,Viktória,Natália,Kristína,Laura,Simona,Zuzana,Lucia"),
                LastNames = L("Horváth,Kováč,Varga,Tóth,Nagy,Baláž,Szabó,Molnár,Balog,Lukáč,Novák,Kollár,Polák,Krajčí,Hudák,Oravec,Urban,Šimko,Gajdoš,Bartoš"),
                Streets = L("Hlavná ulica,Školská ulica,Záhradná ulica,Štúrova ulica,Mierová ulica,Nová ulica") }
        };

        public const string Male = "Erkek";
        public const string Female = "Kadın";

        // Şablondaki 10 hazır profil fotoğrafının hangileri erkek, hangileri kadın (dosya adı: avatar{numara}.jpg)
        private static readonly int[] MaleAvatars = { 1, 3, 5, 6, 7, 10 };
        private static readonly int[] FemaleAvatars = { 2, 4, 8, 9 };

        // Cinsiyete uygun bir profil fotoğrafı döner. "seed" aynı müşteriye hep aynı fotoğraf gelsin diye (ör. müşteri Id'si).
        public static string GetAvatarUrl(string? gender, int seed)
        {
            var avatars = gender == Female ? FemaleAvatars : MaleAvatars;
            var number = avatars[Math.Abs(seed) % avatars.Length];
            return $"/html/assets/images/xs/avatar{number}.jpg";
        }

        // İsimden cinsiyet bulur (cinsiyet bilgisi olmayan eski kayıtları düzeltmek için).
        // Aynı isim farklı ülkelerde farklı cinsiyette olabiliyor (Luca: İtalya'da erkek, Macaristan'da kadın),
        // o yüzden önce müşterinin kendi ülkesinin listesine bakıyorum.
        public static string GuessGender(string? country, string? firstName)
        {
            var own = Countries.FirstOrDefault(x => x.Name == country);
            if (own != null)
            {
                if (own.FemaleNames.Contains(firstName)) return Female;
                if (own.MaleNames.Contains(firstName)) return Male;
            }

            if (Countries.Any(x => x.FemaleNames.Contains(firstName))) return Female;
            return Male;
        }

        public static readonly string[] Districts = L("Merkez,Kuzey,Güney,Doğu,Batı,Eski Şehir,Liman,İstasyon,Üniversite,Sanayi");

        public static readonly string[] CustomerDescriptions =
        {
            "Bireysel müşteri",
            "Kurumsal müşteri",
            "Kampanya dönemlerinde alışveriş yapıyor",
            "Bülten abonesi",
            "Mobil uygulama üzerinden alışveriş yapıyor"
        };

        public static readonly string[] OriginCountries = L("Almanya,Türkiye,İtalya,Fransa,İspanya,Hollanda,Polonya,Çin,Çin,Güney Kore,Japonya,ABD,Vietnam,Hindistan");

        // Not: Marka adlarını bilerek uydurdum, gerçek marka adı kullanmak istemedim.
        public static readonly CategoryInfo[] Categories =
        {
            new CategoryInfo { Name = "Elektronik", Weight = 15, Growth = 0.25,
                Brands = L("Voltix,Nexora,Orbiton,Pixelon,Zentra,Kuvars,Lumina,Teknova"),
                Variants = L("Siyah,Beyaz,Gri,Lacivert"),
                Types = new[] { new ProductTypeInfo("Kablosuz Kulaklık", 25, 180), new ProductTypeInfo("Akıllı Saat", 60, 350), new ProductTypeInfo("Bluetooth Hoparlör", 20, 160),
                    new ProductTypeInfo("Tablet", 150, 700), new ProductTypeInfo("Powerbank", 15, 70), new ProductTypeInfo("Web Kamerası", 25, 120),
                    new ProductTypeInfo("Oyuncu Mouse", 18, 90), new ProductTypeInfo("Mekanik Klavye", 40, 170), new ProductTypeInfo("Monitör", 120, 600), new ProductTypeInfo("Akıllı Telefon", 180, 950) } },

            new CategoryInfo { Name = "Ev & Dekorasyon", Weight = 12, Growth = 0.05,
                Brands = L("Evora,Casalina,Nordhem,Lunaria,Dekoria,Maviev,Tahta Ev,Solea"),
                Variants = L("Krem,Antrasit,Ceviz,Beyaz"),
                Types = new[] { new ProductTypeInfo("Masa Lambası", 18, 95), new ProductTypeInfo("Kırlent Seti", 12, 55), new ProductTypeInfo("Duvar Saati", 15, 70),
                    new ProductTypeInfo("Halı", 45, 320), new ProductTypeInfo("Perde", 20, 110), new ProductTypeInfo("Kitaplık", 60, 280),
                    new ProductTypeInfo("Ayna", 25, 150), new ProductTypeInfo("Nevresim Takımı", 30, 120), new ProductTypeInfo("Vazo", 10, 60), new ProductTypeInfo("Sehpa", 35, 190) } },

            new CategoryInfo { Name = "Kozmetik & Kişisel Bakım", Weight = 11, Growth = 0.30,
                Brands = L("Bellaria,Purea,Derma Lab,Florens,Velura,Naturel+,Lavin,Mirabel"),
                Variants = L("50 ml,100 ml,200 ml,Seyahat Boy"),
                Types = new[] { new ProductTypeInfo("Nemlendirici Krem", 8, 45), new ProductTypeInfo("Şampuan", 5, 25), new ProductTypeInfo("Parfüm", 25, 140),
                    new ProductTypeInfo("Güneş Kremi", 9, 35), new ProductTypeInfo("Yüz Temizleme Jeli", 7, 30), new ProductTypeInfo("Saç Bakım Yağı", 8, 38),
                    new ProductTypeInfo("El Kremi", 4, 18), new ProductTypeInfo("Serum", 12, 65), new ProductTypeInfo("Duş Jeli", 4, 16), new ProductTypeInfo("Tıraş Seti", 15, 60) } },

            new CategoryInfo { Name = "Moda & Giyim", Weight = 13, Growth = 0.10,
                Brands = L("Moden,Urbanio,Linea,Kuzey Giyim,Atlas Wear,Vesta,Portia,Indigo Lab"),
                Variants = L("Siyah,Beyaz,Lacivert,Bej"),
                Types = new[] { new ProductTypeInfo("Tişört", 8, 35), new ProductTypeInfo("Kot Pantolon", 25, 90), new ProductTypeInfo("Sweatshirt", 20, 75),
                    new ProductTypeInfo("Mont", 50, 240), new ProductTypeInfo("Gömlek", 18, 70), new ProductTypeInfo("Elbise", 25, 130),
                    new ProductTypeInfo("Spor Ayakkabı", 35, 160), new ProductTypeInfo("Kazak", 22, 85), new ProductTypeInfo("Sırt Çantası", 20, 95), new ProductTypeInfo("Atkı", 8, 30) } },

            new CategoryInfo { Name = "Spor & Outdoor", Weight = 8, Growth = 0.20,
                Brands = L("Aktivo,Zirve,Trailon,Fitora,Rota Sport,Dalga,Kondis,Peakline"),
                Variants = L("Standart,Pro,Lite,Plus"),
                Types = new[] { new ProductTypeInfo("Yoga Matı", 12, 55), new ProductTypeInfo("Dambıl Seti", 25, 140), new ProductTypeInfo("Kamp Çadırı", 60, 380),
                    new ProductTypeInfo("Uyku Tulumu", 30, 150), new ProductTypeInfo("Koşu Bandı", 280, 900), new ProductTypeInfo("Matara", 8, 30),
                    new ProductTypeInfo("Bisiklet Kaskı", 25, 110), new ProductTypeInfo("Trekking Batonu", 18, 75), new ProductTypeInfo("Direnç Bandı", 6, 25), new ProductTypeInfo("Spor Çantası", 18, 70) } },

            new CategoryInfo { Name = "Kitap & Kırtasiye", Weight = 7, Growth = -0.15,
                Brands = L("Sayfa,Kalemlik,Defterhane,Mürekkep,Okurya,Çizgi Atölye,Notaria,Papirus"),
                Variants = L("A4,A5,Cep Boy,Özel Baskı"),
                Types = new[] { new ProductTypeInfo("Roman", 6, 22), new ProductTypeInfo("Ajanda", 8, 30), new ProductTypeInfo("Dolma Kalem", 12, 85),
                    new ProductTypeInfo("Defter Seti", 6, 25), new ProductTypeInfo("Boyama Kalemi Seti", 7, 35), new ProductTypeInfo("Kişisel Gelişim Kitabı", 7, 24),
                    new ProductTypeInfo("Çocuk Kitabı", 5, 18), new ProductTypeInfo("Masa Planlayıcı", 6, 20), new ProductTypeInfo("Eskiz Defteri", 6, 28), new ProductTypeInfo("Yapışkan Not Seti", 3, 10) } },

            new CategoryInfo { Name = "Oyuncak & Hobi", Weight = 6, Growth = 0.00,
                Brands = L("Minikum,Oyunca,Lodos Toys,Bulmaca Evi,Kutup,Pati Oyun,Renkli Dünya,Hobimo"),
                Variants = L("Klasik,Mini,Maxi,Özel Seri"),
                Types = new[] { new ProductTypeInfo("Yapboz", 8, 35), new ProductTypeInfo("Kutu Oyunu", 15, 60), new ProductTypeInfo("Yapı Blokları", 18, 120),
                    new ProductTypeInfo("Uzaktan Kumandalı Araba", 25, 130), new ProductTypeInfo("Peluş Oyuncak", 8, 40), new ProductTypeInfo("Maket Seti", 15, 85),
                    new ProductTypeInfo("Oyun Hamuru Seti", 6, 22), new ProductTypeInfo("Satranç Takımı", 12, 70), new ProductTypeInfo("Bebek Evi", 30, 150), new ProductTypeInfo("Uçurtma", 5, 18) } },

            new CategoryInfo { Name = "Mutfak Gereçleri", Weight = 9, Growth = 0.15,
                Brands = L("Lezzetia,Ocakbaşı,Karamela,Çelikhan,Mutfakça,Bakır Ev,Sofram,Granita"),
                Variants = L("Küçük Boy,Orta Boy,Büyük Boy,Set"),
                Types = new[] { new ProductTypeInfo("Tencere Seti", 40, 220), new ProductTypeInfo("Tava", 15, 70), new ProductTypeInfo("Bıçak Seti", 20, 110),
                    new ProductTypeInfo("Kahve Makinesi", 35, 280), new ProductTypeInfo("Blender", 25, 130), new ProductTypeInfo("Çay Seti", 15, 65),
                    new ProductTypeInfo("Saklama Kabı Seti", 10, 40), new ProductTypeInfo("Kesme Tahtası", 6, 28), new ProductTypeInfo("Tost Makinesi", 25, 95), new ProductTypeInfo("Yemek Takımı", 35, 180) } },

            new CategoryInfo { Name = "Süpermarket & Gıda", Weight = 8, Growth = 0.35,
                Brands = L("Tarladan,Bereket,Anadolu Lezzet,Doğal Sepet,Zeytindalı,Kahvecim,Tatlıca,Organika"),
                Variants = L("250 g,500 g,1 kg,Avantaj Paketi"),
                Types = new[] { new ProductTypeInfo("Filtre Kahve", 6, 22), new ProductTypeInfo("Zeytinyağı", 8, 35), new ProductTypeInfo("Kuruyemiş Karışımı", 6, 25),
                    new ProductTypeInfo("Bal", 8, 30), new ProductTypeInfo("Bitki Çayı", 3, 12), new ProductTypeInfo("Bitter Çikolata", 3, 14),
                    new ProductTypeInfo("Makarna", 2, 8), new ProductTypeInfo("Granola", 4, 14), new ProductTypeInfo("Reçel", 3, 12), new ProductTypeInfo("Baharat Seti", 6, 24) } },

            new CategoryInfo { Name = "Anne & Bebek", Weight = 4, Growth = 0.10,
                Brands = L("Minibebe,Ninni,Pamukça,Bebeto,Kanguru,Tatlı Uyku,Minikler,Lolipop"),
                Variants = L("0-6 Ay,6-12 Ay,12-24 Ay,Standart"),
                Types = new[] { new ProductTypeInfo("Bebek Arabası", 120, 520), new ProductTypeInfo("Mama Sandalyesi", 45, 190), new ProductTypeInfo("Biberon Seti", 8, 35),
                    new ProductTypeInfo("Bebek Battaniyesi", 10, 45), new ProductTypeInfo("Oto Koltuğu", 80, 340), new ProductTypeInfo("Emzirme Yastığı", 15, 50),
                    new ProductTypeInfo("Bebek Tulumu", 8, 30), new ProductTypeInfo("Diş Kaşıyıcı", 3, 12), new ProductTypeInfo("Bebek Telsizi", 35, 150), new ProductTypeInfo("Islak Mendil Paketi", 3, 14) } },

            new CategoryInfo { Name = "Evcil Hayvan", Weight = 4, Growth = 0.40,
                Brands = L("Patiko,Miyav,Kuyruk,Petora,Dostum,Tüylü,Hav Hav,Pati Dünyası"),
                Variants = L("Küçük Irk,Orta Irk,Büyük Irk,Standart"),
                Types = new[] { new ProductTypeInfo("Kedi Maması", 8, 45), new ProductTypeInfo("Köpek Maması", 10, 60), new ProductTypeInfo("Kedi Tırmalama Tahtası", 15, 85),
                    new ProductTypeInfo("Köpek Tasması", 6, 28), new ProductTypeInfo("Kedi Kumu", 5, 20), new ProductTypeInfo("Evcil Hayvan Yatağı", 18, 80),
                    new ProductTypeInfo("Taşıma Çantası", 20, 90), new ProductTypeInfo("Mama Kabı", 4, 20), new ProductTypeInfo("Ödül Maması", 3, 12), new ProductTypeInfo("Akvaryum", 40, 240) } },

            new CategoryInfo { Name = "Bahçe & Yapı Market", Weight = 3, Growth = -0.05,
                Brands = L("Usta İşi,Yeşil Bahçe,Tamirci,Çekiç,Toprak Ana,Demirci,Bahçıvan,Atölye+"),
                Variants = L("Standart,Profesyonel,Kompakt,Set"),
                Types = new[] { new ProductTypeInfo("Şarjlı Matkap", 45, 220), new ProductTypeInfo("Bahçe Hortumu", 15, 60), new ProductTypeInfo("Tornavida Seti", 10, 45),
                    new ProductTypeInfo("Çim Biçme Makinesi", 140, 620), new ProductTypeInfo("Saksı Seti", 8, 35), new ProductTypeInfo("Budama Makası", 10, 40),
                    new ProductTypeInfo("Alet Çantası", 25, 110), new ProductTypeInfo("Merdiven", 40, 160), new ProductTypeInfo("Bahçe Aydınlatması", 12, 55), new ProductTypeInfo("Mangal", 35, 190) } }
        };

        // Not: Sipariş durumları ve ödeme yöntemleri projenin her yerinde aynı metinlerle karşılaştırılıyor
        // ("Tamamlandı", "İptal Edildi" gibi), o yüzden üretirken de birebir aynı metinleri kullanıyorum.
        public static readonly string[] OrderStatuses = { "Tamamlandı", "İptal Edildi", "Kargoda", "Hazırlanıyor", "Beklemede" };
        public static readonly string[] PaymentMethods = { "Kredi Kartı", "Banka Kartı", "PayPal", "Google Pay", "Havale / EFT" };

        public static readonly string[] OrderNotes =
        {
            "Hediye paketi olsun lütfen.",
            "Kapıda kimse yoksa komşuya bırakabilirsiniz.",
            "Mesai saatleri içinde teslim edilsin.",
            "Fatura kurumsal kesilsin.",
            "Teslimattan önce arayınız.",
            "Kırılacak ürün, dikkatli paketlensin."
        };

        public static readonly string[] PurchaseTypes = { "Web Sitesi", "Mobil Uygulama", "Mağaza" };

        public static readonly string[] PositiveReviews =
        {
            "Ürün tam beklediğim gibi geldi, çok memnun kaldım.",
            "Kargo çok hızlıydı, paketleme de özenliydi. Teşekkürler.",
            "Fiyatına göre kalitesi gerçekten iyi, tavsiye ederim.",
            "İkinci kez sipariş veriyorum, yine sorunsuz ulaştı.",
            "Görseldekiyle birebir aynı, kullanımı da çok rahat.",
            "Hediye olarak aldım, çok beğenildi.",
            "Beklediğimden bile iyi çıktı, tekrar alırım."
        };

        public static readonly string[] NeutralReviews =
        {
            "Ürün fena değil ama kargo biraz gecikti.",
            "İdare eder, fiyatına göre normal bir ürün.",
            "Ürün güzel fakat paketleme daha özenli olabilirdi.",
            "Beklentimi tam karşılamadı ama iş görüyor.",
            "Kalitesi ortalama, indirimde alınırsa mantıklı."
        };

        public static readonly string[] NegativeReviews =
        {
            "Ürün hasarlı geldi, iade sürecini başlattım.",
            "Kargo çok geç ulaştı, müşteri hizmetlerine de zor ulaştım.",
            "Görseldeki ürünle gelen ürün aynı değil, hayal kırıklığı.",
            "Birkaç kullanımdan sonra bozuldu, tavsiye etmiyorum.",
            "Yanlış ürün gönderilmiş, değişim için günlerdir bekliyorum."
        };

        public static readonly (string Subject, string Text)[] Messages =
        {
            ("Siparişim nerede?", "Merhaba, geçen hafta verdiğim sipariş hâlâ kargoya verilmemiş görünüyor. Bilgi verebilir misiniz?"),
            ("İade talebi", "Aldığım ürün bedenime uymadı, iade etmek istiyorum. Süreç nasıl işliyor?"),
            ("Fatura bilgisi", "Siparişimin faturasını kurumsal olarak düzenleyebilir misiniz? Vergi bilgilerimi iletebilirim."),
            ("Teşekkür", "Siparişim çok hızlı ulaştı, paketleme de çok özenliydi. Emeği geçen herkese teşekkürler."),
            ("Ürün hakkında soru", "Sitenizdeki ürünün garanti süresi kaç yıl? Yedek parça desteği var mı?"),
            ("Adres değişikliği", "Siparişimi verdikten sonra taşındım, teslimat adresimi güncelleyebilir miyiz?"),
            ("Kampanya hakkında", "Bülteninizde gördüğüm indirim kodu sepette çalışmadı, yardımcı olabilir misiniz?"),
            ("Eksik ürün", "Paketimden iki ürünün biri eksik çıktı. Eksik ürünü ne zaman gönderebilirsiniz?"),
            ("Ödeme sorunu", "Kartımdan iki kez çekim yapılmış görünüyor, kontrol edebilir misiniz?"),
            ("Stok bilgisi", "Aradığım ürün tükenmiş görünüyor, yeniden ne zaman stoğa girer?"),
            ("Öneri", "Mobil uygulamanıza sipariş takibi için bildirim özelliği eklerseniz çok iyi olur."),
            ("Değişim talebi", "Aldığım ürünün rengini değiştirmek istiyorum, mümkün mü?")
        };

        public static readonly (string Subject, string Text)[] ToxicMessages =
        {
            ("Rezalet hizmet", "Bu kadar beceriksiz bir firma görmedim, hepiniz işinizi bilmiyorsunuz. Paramı hemen geri verin!"),
            ("Yeter artık", "Üç haftadır oyalıyorsunuz, sizin gibi sorumsuz bir ekiple bir daha asla muhatap olmam!")
        };
    }
}
