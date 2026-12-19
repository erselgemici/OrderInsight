using Microsoft.AspNetCore.Mvc;
using OrderInsight.Context;

namespace OrderInsight.ViewComponents.CustomerDetailViewComponents
{
    public class _CustomerDetailMainCoverTableComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _CustomerDetailMainCoverTableComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        // id, sayfadan Component.InvokeAsync("...", new { id = ... }) ile gönderiliyor
        public IViewComponentResult Invoke(int id)
        {
            var value = _context.Customers.Where(x => x.CustomerId == id).FirstOrDefault();
            return View(value);
        }
    }
}
