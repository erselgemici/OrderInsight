using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    // Giriş yapmış her kullanıcının (rolü ne olursa olsun) kendi hesabıyla ilgili işlemleri
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Index", "Login");

            var errors = new List<string>();

            if (string.IsNullOrEmpty(model.CurrentPassword) || string.IsNullOrEmpty(model.NewPassword))
                errors.Add("Mevcut şifre ve yeni şifre boş bırakılamaz.");
            else if (model.NewPassword != model.ConfirmPassword)
                errors.Add("Yeni şifre ile tekrarı aynı olmalı.");

            if (errors.Count == 0)
            {
                // Mevcut şifre yanlışsa Identity "PasswordMismatch" hatası dönüyor (TurkishIdentityErrorDescriber'da Türkçesi var)
                var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

                if (result.Succeeded)
                {
                    // Şifre değişince güvenlik damgası da değişiyor; oturumu yenilemezsem kullanıcı bir süre sonra atılırdı
                    await _signInManager.RefreshSignInAsync(user);
                    TempData["Success"] = "Şifreniz değiştirildi.";
                    return RedirectToAction("ChangePassword");
                }

                errors.AddRange(result.Errors.Select(x => x.Description));
            }

            ViewBag.Errors = errors;
            return View();
        }
    }
}
