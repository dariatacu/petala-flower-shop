using FlorariaPetala.Data;
using FlorariaPetala.Models;
using FlorariaPetala.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Services;

// Logica comună pentru coș și comenzi: calculul totalurilor și validarea codurilor de reducere.
public class ShopService(ApplicationDbContext db)
{
    // Livrare la domiciliu gratuită pentru comenzile de peste această valoare.
    // Se calculează pe valoarea produselor, FĂRĂ reducerea din codul promoțional.
    public const decimal FreeDeliveryThreshold = 500m;

    public Task<List<CartItem>> GetCartAsync(string userId) =>
        db.CartItems
            .Include(c => c.Product).ThenInclude(p => p!.Category)
            .Include(c => c.Product).ThenInclude(p => p!.DeliveryMethod)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Id)
            .ToListAsync();

    // Modalitatea propusă implicit: cea mai rapidă/scumpă cerută de produsele din coș.
    public static int? SuggestedDeliveryId(IEnumerable<CartItem> items) =>
        items.Select(i => i.Product?.DeliveryMethod).Where(d => d != null)
             .OrderByDescending(d => d!.Cost).FirstOrDefault()?.Id;

    public async Task<(DiscountCode? code, string? error)> FindDiscountAsync(string? code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code)) return (null, null);
        var normalized = code.Trim().ToUpperInvariant();
        var discount = await db.DiscountCodes.FirstOrDefaultAsync(d => d.Code == normalized);
        if (discount is null || !discount.IsActive)
            return (null, $"Codul „{normalized}” nu există sau a expirat.");
        if (subtotal < discount.MinOrderValue)
            return (null, $"Codul {discount.Code} este valabil doar pentru comenzi de minim {Format.Price(discount.MinOrderValue)}.");
        return (discount, null);
    }

    public static OrderTotals Calculate(IEnumerable<CartItem> items, DeliveryMethod? delivery, DiscountCode? discount)
    {
        var subtotal = items.Sum(i => (i.Product?.Price ?? 0) * i.Quantity);
        var discountValue = discount is null ? 0 : Math.Round(subtotal * discount.Percent / 100m, 2);
        var free = subtotal >= FreeDeliveryThreshold;   // codul de reducere nu influențează pragul
        return new OrderTotals
        {
            Subtotal = subtotal,
            Discount = discountValue,
            DiscountCode = discount?.Code,
            DiscountPercent = discount?.Percent ?? 0,
            FreeDelivery = free,
            DeliveryCost = free || delivery is null ? 0 : delivery.Cost
        };
    }

    // Produsele favorite ale utilizatorului; încărcate o singură dată pe request (serviciul e scoped).
    private HashSet<int>? _wishlistIds;
    public async Task<HashSet<int>> WishlistIdsAsync(string? userId)
    {
        if (userId is null) return [];
        return _wishlistIds ??= (await db.WishlistItems.Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync()).ToHashSet();
    }

    public Task<int> OutOfStockCountAsync() => db.Products.CountAsync(p => p.Stock <= 0);

    public async Task<(int cart, int wishlist)> CountsAsync(string userId) =>
        (await db.CartItems.Where(c => c.UserId == userId).SumAsync(c => (int?)c.Quantity) ?? 0,
         await db.WishlistItems.CountAsync(w => w.UserId == userId));
}
