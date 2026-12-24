using Microsoft.EntityFrameworkCore;
using Notix.Api.Data;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;

namespace Notix.Api.Repositories.Implementations;

public class OrderRepository(NotixDbContext db) : Repository<Order>(db), IOrderRepository
{
    public Task<Order?> GetByStripeSessionIdAsync(string stripeSessionId) => Set
        .Include(o => o.Items)
        .FirstOrDefaultAsync(o => o.StripeSessionId == stripeSessionId);

    public Task<bool> HasPurchasedAsync(int userId, int materialId) => Db.OrderItems
        .AnyAsync(i => i.MaterialId == materialId
                       && i.Order.BuyerId == userId
                       && i.Order.Status == OrderStatus.Paid);

    public Task<List<OrderItem>> GetPaidItemsAsync(int buyerId) => Db.OrderItems
        .Where(i => i.Order.BuyerId == buyerId && i.Order.Status == OrderStatus.Paid)
        .Include(i => i.Order)
        .Include(i => i.Material).ThenInclude(m => m.Category)
        .Include(i => i.Material).ThenInclude(m => m.Subject).ThenInclude(s => s.Faculty).ThenInclude(f => f.University)
        .OrderByDescending(i => i.Order.PaidAt)
        .ThenByDescending(i => i.Id)
        .AsNoTracking()
        .ToListAsync();
}
