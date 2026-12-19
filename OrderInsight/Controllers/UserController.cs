using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;
using OrderInsight.Models;
using OrderInsight.Services;

namespace OrderInsight.Controllers
{
    // Kullanıcı yönetimi: sadece Yönetici rolü girebilir
    [Authorize(Roles = AppRoles.Admin)]
    public class UserController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MailService _mailService;

        public UserController(UserManager<AppUser> userManager, MailService mailService)
        {
            _userManager = userManager;
            _mailService = mailService;
        }

        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);
            var users = _userManager.Users.OrderBy(x => x.Id).ToList();
            var values = new List<UserListItemViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                values.Add(new UserListItemViewModel
                {
                    Id = user.Id,
                    FullName = $"{user.Name} {user.Surname}",
                    UserName = user.UserName!,
                    Email = user.Email!,
                    Role = roles.FirstOrDefault() ?? "-",
                    EmailConfirmed = user.EmailConfirmed,
                    IsLockedOut = await _userManager.IsLockedOutAsync(user),
                    IsCurrentUser = user.Id.ToString() == currentUserId
                });
            }

            ViewBag.MailConfigured = _mailService.IsConfigured;
            return View(values);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(int id, string role)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || !AppRoles.All.Contains(role))
                return RedirectToAction("Index");

            // Not: Sistemde en az bir yönetici kalmak zorunda. Son yönetici İzleyici yapılırsa kullanıcı ekleyebilecek,
            // kayıt düzenleyebilecek kimse kalmaz ve bunu panelden düzeltmenin yolu da olmaz.
            if (role != AppRoles.Admin && await IsLastAdminAsync(user))
            {
                TempData["Error"] = "Sistemdeki son yöneticinin rolü değiştirilemez.";
                return RedirectToAction("Index");
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);

            // Güvenlik damgasını yeniliyorum ki kullanıcının açık oturumundaki eski rol bilgisi geçersiz kalsın
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["Success"] = $"{user.Name} {user.Surname} artık {role}. Değişiklik kullanıcının bir sonraki girişinde geçerli olur.";
            return RedirectToAction("Index");
        }

        // Yönetici, şifresini unutan kullanıcıya yeni şifre belirler (mail sunucusu olmayan kurulumlarda tek yol bu)
        [HttpPost]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return RedirectToAction("Index");

            if (string.IsNullOrEmpty(newPassword))
            {
                TempData["Error"] = "Yeni şifre boş bırakılamaz.";
                return RedirectToAction("Index");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (result.Succeeded)
            {
                // Hesap hatalı denemeler yüzünden kilitlendiyse kilidi de kaldırıyorum
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                TempData["Success"] = $"{user.Name} {user.Surname} için yeni şifre belirlendi.";
            }
            else
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(x => x.Description));
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ResendConfirmation(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.EmailConfirmed)
                return RedirectToAction("Index");

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action("ConfirmEmail", "Login", new { userId = user.Id, token }, Request.Scheme);

            bool sent = await _mailService.SendAsync(user.Email!, $"{user.Name} {user.Surname}", "OrderInsight - E-posta adresinizi doğrulayın",
                $"<p>Merhaba {user.Name},</p><p>OrderInsight paneline giriş yapabilmek için e-posta adresinizi doğrulayın:</p><p><a href=\"{link}\">E-posta adresimi doğrula</a></p>");

            if (sent)
                TempData["Success"] = "Doğrulama bağlantısı tekrar gönderildi.";
            else
                TempData["Error"] = "Mail gönderilemedi. Mail sunucusu ayarlarını kontrol edin.";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return RedirectToAction("Index");

            if (user.Id.ToString() == _userManager.GetUserId(User))
            {
                TempData["Error"] = "Kendi hesabınızı silemezsiniz.";
                return RedirectToAction("Index");
            }

            if (await IsLastAdminAsync(user))
            {
                TempData["Error"] = "Sistemdeki son yönetici silinemez.";
                return RedirectToAction("Index");
            }

            await _userManager.DeleteAsync(user);
            TempData["Success"] = $"{user.Name} {user.Surname} silindi.";
            return RedirectToAction("Index");
        }

        private async Task<bool> IsLastAdminAsync(AppUser user)
        {
            if (!await _userManager.IsInRoleAsync(user, AppRoles.Admin))
                return false;

            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            return admins.Count <= 1;
        }
    }
}
