using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Dtos.Product;
using Refacto.DotNet.Controllers.Services.Impl;
using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Controllers
{
    [ApiController]
    [Route("orders")]
    public class OrdersController : ControllerBase
    {
        private readonly ProductService _productService;
        private readonly AppDbContext _context;

        public OrdersController(ProductService productService, AppDbContext context)
        {
            _productService = productService;
            _context = context;
        }

        [HttpPost("/{orderId}/processOrder")]
        public ActionResult<OrderResponseDto> ProcessOrder(long orderId)
        {
            var order = _context.Orders 
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null)
                return NotFound();

            foreach (var product in order.Items)
            {
                ProcessProduct(product);
            }

            return new OrderResponseDto(order.Id);
        }

        private void ProcessProduct(Product product)
        {
            switch (product.Type)
            {
                case ProductType.Normal:
                    _productService.HandleNormalProduct(product);
                    break;
                case ProductType.Seasonal:
                    _productService.HandleSeasonalProduct(product);
                    break;
                case ProductType.Expirable:
                    _productService.HandleExpiredProduct(product);
                    break;
            }
        }
    }
}
