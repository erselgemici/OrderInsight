using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;
using OrderInsight.Services;

namespace OrderInsight.Controllers
{
    // Not: Repoda hazır kullanıcı ya da varsayılan şifre yok. Sistemde hiç kullanıcı yokken kayıt sayfası herkese açık
    // (ilk yöneticiyi oluşturmak için). İlk kullanıcı oluştuktan sonra bu sayfaya sadece Yönetici rolündeki kullanıcılar girebiliyor;
    // yani yeni kullanıcıyı ancak bir yönetici ekleyebiliyor. Yoksa adresi bilen herkes kendine hesap açıp panele girebilirdi.
    [AllowAnonymous]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly MailService _mailService;

        public RegisterController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, MailService mailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _mailService = mailService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (!CanRegister())
                return RedirectToAction("AccessDenied", "Login");

            ViewBag.IsFirstUser = !_userManager.Users.Any();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(RegisterViewModel model)
        {
            if (!CanRegister())
                return RedirectToAction("AccessDenied", "Login");

            bool isFirstUser = !_userManager.Users.Any();
            ViewBag.IsFirstUser = isFirstUser;

            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.Surname))
                errors.Add("Ad ve soyad boş bırakılamaz.");

            if (string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Email))
                errors.Add("Kullanıcı adı ve e-posta boş bırakılamaz.");

            if (string.IsNullOrEmpty(model.Password))
                errors.Add("Şifre boş bırakılamaz.");
            else if (model.Password != model.ConfirmPassword)
                errors.Add("Şifre ile şifre tekrarı aynı olmalı.");

            // İlk kullanıcı her zaman Yönetici. Sonrakilerde rol formdan geliyor; listede olmayan bir değer gönderilirse İzleyici sayıyorum.
            string role = isFirstUser ? AppRoles.Admin : (model.Role == AppRoles.Admin ? AppRoles.Admin : AppRoles.Viewer);

            if (errors.Count == 0)
            {
                // Mail sunucusu ayarlıysa yeni kullanıcı e-postasını doğrulamak zorunda. İlk kullanıcı ve mail ayarı
                // olmayan kurulumlarda doğrulanmış sayılıyor (yoksa sisteme giriş yapabilecek kimse kalmazdı).
                bool needsConfirmation = !isFirstUser && _mailService.IsConfigured;

                var user = new AppUser
                {
                    Name = model.Name.Trim(),
                    Surname = model.Surname.Trim(),
                    UserName = model.UserName.Trim(),
                    Email = model.Email.Trim(),
                    EmailConfirmed = !needsConfirmation
                };

                // Şifre kuralları (uzunluk, büyük-küçük harf, rakam, özel karakter) Identity tarafından kontrol ediliyor
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, role);

                    // İlk kullanıcıysa direkt giriş yaptırıp panele alıyorum
                    if (isFirstUser)
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return RedirectToAction("Index", "Dashboard");
                    }

                    if (needsConfirmation)
                    {
                        bool sent = await SendConfirmationMailAsync(user);
                        TempData["Success"] = sent
                            ? $"{user.Name} {user.Surname} oluşturuldu. E-posta adresine doğrulama bağlantısı gönderildi."
                            : $"{user.Name} {user.Surname} oluşturuldu ama doğrulama maili gönderilemedi. Kullanıcılar sayfasından tekrar gönderebilirsiniz.";
                    }
                    else
                    {
                        TempData["Success"] = $"{user.Name} {user.Surname} adlı kullanıcı oluşturuldu.";
                    }

                    return RedirectToAction("Index", "User");
                }

                errors.AddRange(result.Errors.Select(x => x.Description));
            }

            ViewBag.Errors = errors;
            return View(model);
        }

        // Doğrulama bağlantısı: /Login/ConfirmEmail?userId=..&token=..  (token tek kullanımlık ve o kullanıcıya özel)
        private async Task<bool> SendConfirmationMailAsync(AppUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action("ConfirmEmail", "Login", new { userId = user.Id, token }, Request.Scheme);

            return await _mailService.SendAsync(user.Email!, $"{user.Name} {user.Surname}", "OrderInsight - E-posta adresinizi doğrulayın",
                $"<p>Merhaba {user.Name},</p><p>OrderInsight paneline giriş yapabilmek için e-posta adresinizi doğrulayın:</p><p><a href=\"{link}\">E-posta adresimi doğrula</a></p>");
        }

        // Hiç kullanıcı yoksa herkes (ilk kurulum), varsa sadece Yönetici rolündekiler kayıt oluşturabilir
        private bool CanRegister()
        {
            return User.IsInRole(AppRoles.Admin) || !_userManager.Users.Any();
        }
    }
}
