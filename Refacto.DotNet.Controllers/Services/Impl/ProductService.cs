using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class ProductService
    {
        private readonly INotificationService _notificationService;
        private readonly AppDbContext _context;

        public ProductService(INotificationService notificationService, AppDbContext context)
        {
            _notificationService = notificationService;
            _context = context;
        }
        public void HandleSeasonalProduct(Product product)
        {
            var now = DateTime.UtcNow;

            bool inSeason = product.SeasonStartDate <= now && product.SeasonEndDate >= now;

            if (inSeason)
            {
                if (product.Available > 0)
                {
                    UpdateProductAvailability(product, -1);
                }
                else
                {
                    var expectedRestockDate = now.AddDays(product.LeadTime);

                    if (expectedRestockDate <= product.SeasonEndDate)
                    {
                        _notificationService.SendDelayNotification(product.LeadTime, product.Name);
                        UpdateProductAvailability(product, 0);
                    }
                    else
                    {
                        _notificationService.SendOutOfStockNotification(product.Name);
                    }
                }
            }
            else
            {
                _notificationService.SendOutOfStockNotification(product.Name);
            }
        }

        public void HandleNormalProduct(Product product)
        {
            if (product.Available > 0)
            {
                UpdateProductAvailability(product, -1);
            }
            else if (product.LeadTime > 0)
            {
                _notificationService.SendDelayNotification(product.LeadTime, product.Name);
            }
        }
        
        public void HandleExpiredProduct(Product p)
        {
            if (p.Available > 0 && p.ExpiryDate > DateTime.UtcNow)
            {
                UpdateProductAvailability(p, -1);
            }
            else
            {
                _notificationService.SendExpirationNotification(p.Name, (DateTime)p.ExpiryDate);
                UpdateProductAvailability(p, 0);
            }
        }

        private void UpdateProductAvailability(Product product, int change)
        {
            product.Available += change;
            _context.Entry(product).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
            _ = _context.SaveChanges();
        }
    }
}
