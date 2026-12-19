using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;
using OrderInsight.Services;

namespace OrderInsight.Controllers
{
    public class LoginController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly MailService _mailService;

        public LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager, MailService mailService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _mailService = mailService;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Index(string? returnUrl)
        {
            // Zaten giriş yapmış biri bu sayfaya gelirse tekrar giriş formu göstermeye gerek yok
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Dashboard");

            // Hiç kullanıcı yoksa (ilk kurulum) giriş yapılamaz, kayıt sayfasına yönlendiriyorum
            if (!_userManager.Users.Any())
                return RedirectToAction("Index", "Register");

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Index(LoginViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Password))
            {
                ViewBag.Error = "Kullanıcı adı ve şifre boş bırakılamaz.";
                return View(model);
            }

            // Kullanıcı adı yerine e-posta yazıldıysa onunla da giriş yapılabilsin
            var user = await _userManager.FindByNameAsync(model.UserName.Trim())
                       ?? await _userManager.FindByEmailAsync(model.UserName.Trim());

            if (user != null)
            {
                // lockoutOnFailure: true -> art arda hatalı denemelerde hesap geçici olarak kilitleniyor
                var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    // Not: Url.IsLocalUrl kontrolü önemli. returnUrl adres çubuğundan geldiği için içine başka bir sitenin
                    // adresi yazılıp kullanıcı oraya yönlendirilebilir (open redirect). Sadece site içi adreslere izin veriyorum.
                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                        return Redirect(model.ReturnUrl);

                    return RedirectToAction("Index", "Dashboard");
                }

                // Şifre doğru ama e-posta henüz doğrulanmamış (mail sunucusu ayarlı kurulumlarda)
                if (result.IsNotAllowed)
                {
                    ViewBag.Error = "E-posta adresiniz henüz doğrulanmamış. Size gönderilen bağlantıya tıklayın ya da yöneticinizden yeniden göndermesini isteyin.";
                    return View(model);
                }

                if (result.IsLockedOut)
                {
                    ViewBag.Error = "Çok fazla hatalı deneme yapıldı. Hesap 5 dakikalığına kilitlendi.";
                    return View(model);
                }
            }

            // Not: "Kullanıcı bulunamadı" ve "şifre yanlış" için bilerek aynı mesajı veriyorum.
            // Ayrı mesaj verirsem dışarıdan biri hangi kullanıcı adlarının kayıtlı olduğunu öğrenebilir.
            ViewBag.Error = "Kullanıcı adı ya da şifre hatalı.";
            return View(model);
        }

        #region Şifremi Unuttum

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ViewBag.MailConfigured = _mailService.IsConfigured;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            ViewBag.MailConfigured = _mailService.IsConfigured;

            if (_mailService.IsConfigured && !string.IsNullOrWhiteSpace(email))
            {
                var user = await _userManager.FindByEmailAsync(email.Trim());

                if (user != null)
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var link = Url.Action("ResetPassword", "Login", new { userId = user.Id, token }, Request.Scheme);

                    await _mailService.SendAsync(user.Email!, $"{user.Name} {user.Surname}", "OrderInsight - Şifre sıfırlama",
                        $"<p>Merhaba {user.Name},</p><p>Şifrenizi sıfırlamak için aşağıdaki bağlantıya tıklayın. Bu isteği siz yapmadıysanız bu maili dikkate almayın.</p><p><a href=\"{link}\">Şifremi sıfırla</a></p>");
                }
            }

            // Not: Adres kayıtlı olsa da olmasa da aynı mesajı gösteriyorum. Yoksa bu form üzerinden
            // hangi e-posta adreslerinin sistemde kayıtlı olduğu öğrenilebilir.
            ViewBag.Sent = true;
            return View();
        }

        // Maildeki bağlantı buraya geliyor
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPassword(int userId, string token)
        {
            return View(new ResetPasswordViewModel { UserId = userId, Token = token });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(model.NewPassword))
                errors.Add("Yeni şifre boş bırakılamaz.");
            else if (model.NewPassword != model.ConfirmPassword)
                errors.Add("Yeni şifre ile tekrarı aynı olmalı.");

            var user = await _userManager.FindByIdAsync(model.UserId.ToString());

            if (errors.Count == 0)
            {
                // Kullanıcı bulunamazsa da "geçersiz bağlantı" diyorum, ayrıntı vermiyorum
                if (user == null || string.IsNullOrEmpty(model.Token))
                {
                    errors.Add("Bağlantı geçersiz ya da süresi dolmuş. Yeni bir bağlantı isteyin.");
                }
                else
                {
                    var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

                    if (result.Succeeded)
                    {
                        // Maildeki bağlantıya tıklayabildiğine göre e-posta adresi de doğrulanmış oluyor
                        if (!user.EmailConfirmed)
                        {
                            user.EmailConfirmed = true;
                            await _userManager.UpdateAsync(user);
                        }

                        await _userManager.SetLockoutEndDateAsync(user, null);
                        TempData["Success"] = "Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz.";
                        return RedirectToAction("Index");
                    }

                    errors.AddRange(result.Errors.Select(x => x.Description));
                }
            }

            ViewBag.Errors = errors;
            return View(model);
        }

        #endregion

        // Doğrulama mailindeki bağlantı buraya geliyor
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(int userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            bool confirmed = false;

            if (user != null && !string.IsNullOrEmpty(token))
            {
                var result = await _userManager.ConfirmEmailAsync(user, token);
                confirmed = result.Succeeded;
            }

            ViewBag.Confirmed = confirmed;
            return View();
        }

        // Giriş yapmış ama yetkisi olmayan kullanıcıların düştüğü sayfa
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> LogOut()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Login");
        }
    }
}
