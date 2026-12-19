using Microsoft.AspNetCore.Identity;

namespace OrderInsight.Entities
{
    // Not: Panele giriş yapan kullanıcı. IdentityUser'dan türettiğim için kullanıcı adı, e-posta,
    // şifre özeti (hash) gibi alanlar hazır geliyor; ben sadece ad ve soyadı ekledim.
    // <int> yazmamın sebebi Id'nin string (Guid) yerine diğer tablolardaki gibi sayı olması.
    public class AppUser : IdentityUser<int>
    {
        public string Name { get; set; }
        public string Surname { get; set; }
    }
}
