using Microsoft.AspNetCore.Mvc;

namespace OrderInsight.ViewComponents.CustomerDetailViewComponents
{
    public class _CustomerDetailSubHeaderComponentPartial : ViewComponent
    {
        // Not: Alt menüdeki linkler şablondan kalma boş html sayfalarına gidiyordu.
        // Müşterinin id'sini alıp gerçek sayfalara (sipariş analizi, yorum analizi, güncelleme) bağladım.
        public IViewComponentResult Invoke(int id)
        {
            ViewBag.CustomerId = id;
            return View();
        }
    }
}
