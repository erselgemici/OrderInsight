using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace OrderInsight.Services
{
    // Not: E-posta doğrulama ve şifre sıfırlama bağlantılarını gönderen servis (MailKit ile SMTP üzerinden).
    // Sunucu bilgileri User Secrets'tan okunuyor (MailSettings:Host, Port, UserName, Password, From).
    // Ayar yapılmamışsa uygulama mail gerektirmeyen şekilde çalışıyor: kullanıcılar doğrulanmış sayılıyor,
    // şifreyi de yönetici sıfırlıyor.
    public class MailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<MailService> _logger;

        public MailService(IConfiguration configuration, ILogger<MailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_configuration["MailSettings:Host"])
                                    && !string.IsNullOrWhiteSpace(_configuration["MailSettings:From"]);

        // Gönderim başarılıysa true döner. Hata olursa uygulama düşmesin diye yakalayıp false dönüyorum.
        public async Task<bool> SendAsync(string toAddress, string toName, string subject, string htmlBody)
        {
            if (!IsConfigured)
                return false;

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("OrderInsight", _configuration["MailSettings:From"]));
                message.To.Add(new MailboxAddress(toName, toAddress));
                message.Subject = subject;
                message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

                using var client = new SmtpClient();
                client.Timeout = 15000;

                int port = int.TryParse(_configuration["MailSettings:Port"], out var parsedPort) ? parsedPort : 587;

                // Auto: sunucu destekliyorsa şifreli bağlantıya (STARTTLS / SSL) kendisi geçiyor
                await client.ConnectAsync(_configuration["MailSettings:Host"], port, SecureSocketOptions.Auto);

                var userName = _configuration["MailSettings:UserName"];
                if (!string.IsNullOrWhiteSpace(userName))
                    await client.AuthenticateAsync(userName, _configuration["MailSettings:Password"]);

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "E-posta gönderilemedi.");
                return false;
            }
        }
    }
}
