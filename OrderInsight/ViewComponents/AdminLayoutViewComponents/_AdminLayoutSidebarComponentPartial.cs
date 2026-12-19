using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrderInsight.Entities;

namespace OrderInsight.ViewComponents.AdminLayoutViewComponents
{
    public class _AdminLayoutSidebarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;

        public _AdminLayoutSidebarComponentPartial(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        // Not: Menünün üstünde sabit bir isim yazıyordu. Giriş yapan kullanıcının adını ve soyadını gösteriyorum.
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);

            ViewBag.FullName = user != null ? $"{user.Name} {user.Surname}" : "Misafir";
            ViewBag.UserName = user?.UserName;

            // Not: Burada şablonun sabit bir erkek fotoğrafı duruyordu, kim giriş yaparsa yapsın aynı yüz görünüyordu.
            // Kullanıcılar için fotoğraf tutmadığım için adın ve soyadın baş harflerinden bir rozet gösteriyorum.
            ViewBag.Initials = user != null ? $"{user.Name.FirstOrDefault()}{user.Surname.FirstOrDefault()}".ToUpper() : "?";
            ViewBag.Role = user != null ? (await _userManager.GetRolesAsync(user)).FirstOrDefault() : null;

            return View();
        }
    }
}
