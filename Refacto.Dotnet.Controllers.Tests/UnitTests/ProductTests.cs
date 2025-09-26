using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;
using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;
using Refacto.DotNet.Controllers.Services.Impl;

namespace Refacto.DotNet.Controllers.Tests.Services
{
    public class ProductTests
    {
        private readonly Mock<INotificationService> _mockNotificationService;
        private readonly Mock<AppDbContext> _mockDbContext;
        private readonly Mock<DbSet<Product>> _mockDbSet;
        private readonly ProductService _productService;

        public ProductTests()
        {
            _mockNotificationService = new Mock<INotificationService>();
            _mockDbContext = new Mock<AppDbContext>();
            _mockDbSet = new Mock<DbSet<Product>>();
            _ = _mockDbContext.Setup(x => x.Products).ReturnsDbSet(Array.Empty<Product>());
            _productService = new ProductService(_mockNotificationService.Object, _mockDbContext.Object);
        }

        [Fact]
        public void NotifyDelay_Should_SaveChanges_And_SendNotification_ForNormalProduct()
        {
            // GIVEN
            var product = new Product
            {
                LeadTime = 15,
                Available = 0,
                Type = ProductType.Normal,
                Name = "RJ45 Cable"
            };

            // WHEN
            _productService.HandleNormalProduct(product);
            
            // THEN
            Assert.Equal(0, product.Available);
            Assert.Equal(15, product.LeadTime);

            _mockDbContext.Verify(ctx => ctx.SaveChanges(), Times.Once());
            _mockNotificationService.Verify(
                service => service.SendDelayNotification(product.LeadTime, product.Name),
                Times.Once()
                 );
        }

        [Fact]
        public void HandleSeasonalProduct_Should_NotifyOutOfStock_When_LeadTime_Exceeds_Season()
        {
            // GIVEN
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Type = ProductType.Seasonal,
                Name = "Seasonal Fruit",
                Available = 0,
                LeadTime = 10,
                SeasonStartDate = now.AddDays(-5),
                SeasonEndDate = now.AddDays(7) 
            };

            // WHEN
            _productService.HandleSeasonalProduct(product);

            // THEN
            Assert.Equal(0, product.Available);
            _mockDbContext.Verify(ctx => ctx.SaveChanges(), Times.Once());
            _mockNotificationService.Verify(
                service => service.SendOutOfStockNotification(product.Name),
                Times.Once()
            );
        }

        [Fact]
        public void HandleExpiredProduct_Should_NotifyExpiration_And_SetQtyZero_When_Expired()
        {
            // GIVEN
            var expiredDate = DateTime.UtcNow.AddDays(-1);
            var product = new Product
            {
                Type = ProductType.Expirable,
                Name = "Yogurt",
                Available = 5,
                ExpiryDate = expiredDate
            };

            // WHEN
            _productService.HandleExpiredProduct(product);

            // THEN
            Assert.Equal(0, product.Available);
            _mockDbContext.Verify(ctx => ctx.SaveChanges(), Times.Once());
            _mockNotificationService.Verify(
                service => service.SendExpirationNotification(product.Name, expiredDate),
                Times.Once()
            );
        }
    }
}
