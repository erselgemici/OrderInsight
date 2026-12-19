using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;

namespace OrderInsight.Controllers
{
    // Not: Repoda hazır kullanıcı ya da varsayılan şifre yok. Sistemde hiç kullanıcı yokken kayıt sayfası herkese açık
    // (ilk yöneticiyi oluşturmak için). İlk kullanıcı oluştuktan sonra bu sayfaya sadece giriş yapmış kullanıcılar girebiliyor;
    // yani yeni kullanıcıyı ancak mevcut bir kullanıcı ekleyebiliyor. Yoksa adresi bilen herkes kendine hesap açıp panele girebilirdi.
    [AllowAnonymous]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public RegisterController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (!CanRegister())
                return RedirectToAction("Index", "Login");

            ViewBag.IsFirstUser = !_userManager.Users.Any();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(RegisterViewModel model)
        {
            if (!CanRegister())
                return RedirectToAction("Index", "Login");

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

            if (errors.Count == 0)
            {
                var user = new AppUser
                {
                    Name = model.Name.Trim(),
                    Surname = model.Surname.Trim(),
                    UserName = model.UserName.Trim(),
                    Email = model.Email.Trim()
                };

                // Şifre kuralları (uzunluk, büyük-küçük harf, rakam, özel karakter) Identity tarafından kontrol ediliyor
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // İlk kullanıcıysa direkt giriş yaptırıp panele alıyorum
                    if (isFirstUser)
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return RedirectToAction("Index", "Dashboard");
                    }

                    TempData["Success"] = $"{user.Name} {user.Surname} adlı kullanıcı oluşturuldu.";
                    return RedirectToAction("Index", "Register");
                }

                errors.AddRange(result.Errors.Select(x => x.Description));
            }

            ViewBag.Errors = errors;
            return View(model);
        }

        // Hiç kullanıcı yoksa herkes, varsa sadece giriş yapmış olanlar kayıt oluşturabilir
        private bool CanRegister()
        {
            bool isAuthenticated = User.Identity != null && User.Identity.IsAuthenticated;
            return isAuthenticated || !_userManager.Users.Any();
        }
    }
}
