using Microsoft.AspNetCore.Identity;

namespace OrderInsight.Services
{
    // Not: Identity'nin hata mesajları varsayılan olarak İngilizce geliyor ("Passwords must have at least one digit" gibi).
    // Kayıt formunda en sık karşılaşılanları Türkçeleştirdim.
    public class TurkishIdentityErrorDescriber : IdentityErrorDescriber
    {
        public override IdentityError DuplicateUserName(string userName) =>
            new IdentityError { Code = nameof(DuplicateUserName), Description = $"\"{userName}\" kullanıcı adı zaten kullanılıyor." };

        public override IdentityError DuplicateEmail(string email) =>
            new IdentityError { Code = nameof(DuplicateEmail), Description = $"\"{email}\" e-posta adresi zaten kayıtlı." };

        public override IdentityError InvalidUserName(string? userName) =>
            new IdentityError { Code = nameof(InvalidUserName), Description = "Kullanıcı adı sadece harf ve rakamlardan oluşabilir (Türkçe karakter ve boşluk olmadan)." };

        public override IdentityError InvalidEmail(string? email) =>
            new IdentityError { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };

        public override IdentityError PasswordMismatch() =>
            new IdentityError { Code = nameof(PasswordMismatch), Description = "Mevcut şifre hatalı." };

        public override IdentityError InvalidToken() =>
            new IdentityError { Code = nameof(InvalidToken), Description = "Bağlantı geçersiz ya da süresi dolmuş. Yeni bir bağlantı isteyin." };

        public override IdentityError PasswordTooShort(int length) =>
            new IdentityError { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalı." };

        public override IdentityError PasswordRequiresDigit() =>
            new IdentityError { Code = nameof(PasswordRequiresDigit), Description = "Şifrede en az bir rakam olmalı." };

        public override IdentityError PasswordRequiresLower() =>
            new IdentityError { Code = nameof(PasswordRequiresLower), Description = "Şifrede en az bir küçük harf olmalı." };

        public override IdentityError PasswordRequiresUpper() =>
            new IdentityError { Code = nameof(PasswordRequiresUpper), Description = "Şifrede en az bir büyük harf olmalı." };

        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            new IdentityError { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "Şifrede en az bir özel karakter olmalı (. ! * gibi)." };
    }
}
