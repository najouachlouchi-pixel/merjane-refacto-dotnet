using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class ProductService
    {
        private readonly INotificationService _ns; 
        private readonly AppDbContext _ctx;

        public ProductService(INotificationService ns, AppDbContext ctx)
        {
            _ns = ns;
            _ctx = ctx;
        }
        public void NotifyDelay(Product p)
        {
            _ = _ctx.SaveChanges();
            _ns.SendDelayNotification(p.LeadTime, p.Name);
        }

        public void HandleSeasonalProduct(Product p)
    {
         var now = DateTime.UtcNow;
  
        if (p.SeasonStartDate > now)
      {
           _ns.SendOutOfStockNotification(p.Name);
          return;
      }
  
      if (now.AddDays(p.LeadTime) > p.SeasonEndDate)
      {
          _ns.SendOutOfStockNotification(p.Name);
          p.AvailableQty = 0;
          _ = _ctx.SaveChanges();
          return;
      }
  
      NotifyDelay(p);
  }
        public void HandleExpiredProduct(Product p)
        {
            if (p.AvailableQty > 0 && p.ExpiryDate > DateTime.UtcNow)
            {
                p.AvailableQty -= 1;
                _ = _ctx.SaveChanges();
            }
            else
            {
                _ns.SendExpirationNotification(p.Name, (DateTime)p.ExpiryDate);
                p.AvailableQty = 0;
                _ = _ctx.SaveChanges();
            }
        }
    }
}
