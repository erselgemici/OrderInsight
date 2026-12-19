using OrderInsight.Context;
using OrderInsight.Models;

namespace OrderInsight.Tests
{
    // Örnek veriyi üreten listelerin tutarlılığı ve cinsiyet - isim - fotoğraf eşleşmesi
    public class SeedCatalogTests
    {
        [Fact]
        public void HerUlkede_KadinVeErkekIsimListeleriDoluVeAyrik()
        {
            foreach (var country in SeedCatalog.Countries)
            {
                Assert.NotEmpty(country.MaleNames);
                Assert.NotEmpty(country.FemaleNames);

                // Aynı isim aynı ülkede hem kadın hem erkek listesinde olmamalı
                Assert.Empty(country.MaleNames.Intersect(country.FemaleNames));
            }
        }

        [Fact]
        public void GuessGender_ListedekiHerIsimIcinDogruCinsiyetiBulur()
        {
            foreach (var country in SeedCatalog.Countries)
            {
                foreach (var name in country.FemaleNames)
                    Assert.Equal(SeedCatalog.Female, SeedCatalog.GuessGender(country.Name, name));

                foreach (var name in country.MaleNames)
                    Assert.Equal(SeedCatalog.Male, SeedCatalog.GuessGender(country.Name, name));
            }
        }

        [Fact]
        public void GuessGender_AyniIsimFarkliUlkedeFarkliCinsiyetOlabilir()
        {
            // "Luca" İtalya'da erkek, Macaristan'da kadın ismi
            Assert.Equal(SeedCatalog.Male, SeedCatalog.GuessGender("İtalya", "Luca"));
            Assert.Equal(SeedCatalog.Female, SeedCatalog.GuessGender("Macaristan", "Luca"));
        }

        [Fact]
        public void GetAvatarUrl_CinsiyeteUygunFotografDoner()
        {
            var femaleAvatars = new[] { "avatar2.jpg", "avatar4.jpg", "avatar8.jpg", "avatar9.jpg" };

            // Hangi sayı verilirse verilsin kadına kadın, erkeğe erkek fotoğrafı gelmeli
            for (int seed = -5; seed < 200; seed++)
            {
                var female = SeedCatalog.GetAvatarUrl(SeedCatalog.Female, seed);
                var male = SeedCatalog.GetAvatarUrl(SeedCatalog.Male, seed);

                Assert.Contains(femaleAvatars, x => female.EndsWith(x));
                Assert.DoesNotContain(femaleAvatars, x => male.EndsWith(x));
            }
        }

        [Fact]
        public void HerUlkeninHaritaKoordinatiVeBayrakKoduVar()
        {
            foreach (var country in SeedCatalog.Countries)
            {
                Assert.NotEqual(0, CountryCoordinates.GetLat(country.Name));
                Assert.NotEqual(0, CountryCoordinates.GetLon(country.Name));
                Assert.NotNull(CountryCoordinates.GetIsoCode(country.Name));
            }
        }

        [Fact]
        public void UrunKombinasyonlari_VarsayilanUrunSayisinaYetiyor()
        {
            // Ürün adı = marka + tip + varyant. Varsayılan ayardaki ürün sayısı kadar farklı isim üretilebilmeli.
            int combinations = SeedCatalog.Categories.Sum(x => x.Brands.Length * x.Types.Length * x.Variants.Length);

            Assert.True(combinations >= new SeedSettings().ProductCount);
        }

        [Fact]
        public void UrunTiplerinde_FiyatAraligiGecerli()
        {
            foreach (var type in SeedCatalog.Categories.SelectMany(x => x.Types))
            {
                Assert.True(type.MinPrice > 0);
                Assert.True(type.MaxPrice > type.MinPrice);
            }
        }
    }
}
