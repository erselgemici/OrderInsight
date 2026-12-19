using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    public class LoginController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        public LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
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

        [HttpPost]
        public async Task<IActionResult> LogOut()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Login");
        }
    }
}
