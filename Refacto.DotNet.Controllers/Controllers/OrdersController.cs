using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Dtos.Product;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services.Impl;

namespace Refacto.DotNet.Controllers.Controllers
{
    [ApiController]
    [Route("orders")]
    public class OrdersController : ControllerBase
    {
        private readonly ProductService _ps;
        private readonly AppDbContext _ctx;

        public OrdersController(ProductService ps, AppDbContext ctx)
        {
            _ps = ps;
            _ctx = ctx;
        }

        [HttpPost("{orderId}/processOrder")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public ActionResult<ProcessOrderResponse> ProcessOrder(long orderId)
        {
             if (orderId <= 0)
            {
                return BadRequest("Invalid orderId. Must be a positive number.");
            }

            var order = _ctx.Orders
                .Include(o => o.Items)
                .SingleOrDefault(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound($"Order with id {orderId} not found.");
            }

            var products = order.Items;
            bool changesMade = false;

            foreach (var p in products)
            {
                switch (p.Type)
                {
                    case ProductType.Normal:
                        if (p.AvailableQty > 0)
                        {
                            p.AvailableQty -= 1;
                            _ctx.Entry(p).State = EntityState.Modified;
                            changesMade = true;
                        }
                        else if (p.LeadTime > 0)
                        {
                            _ps.NotifyDelay(p);
                        }
                        break;

                    case ProductType.Seasonal:
                        if (DateTime.UtcNow.Date >= p.SeasonStartDate && DateTime.UtcNow.Date <= p.SeasonEndDate && p.AvailableQty > 0)
                        {
                            p.AvailableQty -= 1;
                            changesMade = true;
                        }
                        else
                        {
                            _ps.HandleSeasonalProduct(p);
                        }
                        break;

                    case ProductType.Expirable:
                        if (p.AvailableQty > 0 && p.ExpiryDate > DateTime.UtcNow.Date)
                        {
                            p.AvailableQty -= 1;
                            changesMade = true;
                        }
                        else
                        {
                            _ps.HandleExpiredProduct(p);
                        }
                        break;
                }
            }

            if (changesMade)
            {
                _ctx.SaveChanges();
            }

            return Ok(new ProcessOrderResponse(order.Id));
        }
    }
}