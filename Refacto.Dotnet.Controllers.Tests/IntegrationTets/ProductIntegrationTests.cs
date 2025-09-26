using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;

namespace Refacto.Dotnet.Controllers.Tests.Controllers
{
    [Collection("Sequential")]
    public class ProductIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly AppDbContext _context;
        private readonly Mock<INotificationService> _mockNotificationService;

        public ProductIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _mockNotificationService = new Mock<INotificationService>();

            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                     d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    // Use in-memory DB with a unique name per test to avoid data leakage
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase($"InMemoryDbForTesting-{Guid.NewGuid()}");
                    });

                    // Replace notification service with mock
                    services.AddScoped(_ => _mockNotificationService.Object);
                });
            });

            using var scope = _factory.Services.CreateScope();
            _context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();
        }

        [Fact]
        public async Task ProcessOrderShouldDecrementStockAndReturnOk()
        {
            // Arrange
            var client = _factory.CreateClient();

            var allProducts = CreateProducts();
            var orderItems = new HashSet<Product>(allProducts);
            var order = CreateOrder(orderItems);

            await _context.Products.AddRangeAsync(allProducts);
            await _context.Orders.AddAsync(order);
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            // Act
            var response = await client.PostAsync($"/orders/{order.Id}/processOrder", null);

            // Assert
            response.EnsureSuccessStatusCode();

            var resultOrder = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == order.Id);

            Assert.NotNull(resultOrder);
            Assert.Equal(order.Id, resultOrder.Id);

            var usbCable = resultOrder.Items.First(p => p.Name == "USB Cable");
            Assert.Equal(29, usbCable.Available);

            _mockNotificationService.Verify(
                s => s.SendDelayNotification(It.IsAny<int>(), "USB Dongle"),
                Times.AtLeastOnce
            );
        }

        private static Order CreateOrder(HashSet<Product> products)
        {
            return new Order { Items = products };
        }

        private static List<Product> CreateProducts()
        {
            return new List<Product>
            {
                new Product { LeadTime = 15, Available = 30, Type = ProductType.Normal, Name = "USB Cable" },
                new Product { LeadTime = 10, Available = 0, Type = ProductType.Normal, Name = "USB Dongle" },
                new Product { LeadTime = 15, Available = 30, Type = ProductType.Expirable, Name = "Butter", ExpiryDate = DateTime.Now.AddDays(26) },
                new Product { LeadTime = 90, Available = 6, Type = ProductType.Expirable, Name = "Milk", ExpiryDate = DateTime.Now.AddDays(-2) },
                new Product { LeadTime = 15, Available = 30, Type = ProductType.Seasonal, Name = "Watermelon", SeasonStartDate = DateTime.Now.AddDays(-2), SeasonEndDate = DateTime.Now.AddDays(58) },
                new Product { LeadTime = 15, Available = 30, Type = ProductType.Seasonal, Name = "Grapes", SeasonStartDate = DateTime.Now.AddDays(180), SeasonEndDate = DateTime.Now.AddDays(240) }
            };
        }
    }
}
