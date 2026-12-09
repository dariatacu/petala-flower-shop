using FlorariaPetala.Data;
using FlorariaPetala.Models;
using FlorariaPetala.Services;
using FlorariaPetala.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

[Authorize]
public class OrdersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(SeedData.AdminRole);

    // Istoricul comenzilor utilizatorului curent.
    public async Task<IActionResult> Index()
    {
        var orders = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.DeliveryMethod)
            .Where(o => o.UserId == UserId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.DeliveryMethod)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null || (order.UserId != UserId && !IsAdmin)) return NotFound();
        return View(order);
    }

    // Clientul își poate anula comanda cât timp nu a intrat în pregătire. Stocul se returnează.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();

        if (order.Status != OrderStatus.Plasata)
        {
            TempData["Error"] = "Comanda nu mai poate fi anulată, a intrat deja în pregătire.";
            return RedirectToAction(nameof(Details), new { id });
        }

        RestoreStock(order);
        order.Status = OrderStatus.Anulata;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Comanda #{order.Id} a fost anulată.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Comandă din nou: pune produsele unei comenzi vechi înapoi în coș.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reorder(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();

        var added = 0;
        foreach (var item in order.Items.Where(i => i.Product is { Stock: > 0 }))
        {
            var cart = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == UserId && c.ProductId == item.ProductId);
            var qty = Math.Min((cart?.Quantity ?? 0) + item.Quantity, item.Product!.Stock);
            if (cart is null) db.CartItems.Add(new CartItem { UserId = UserId, ProductId = item.Product.Id, Quantity = qty });
            else cart.Quantity = qty;
            added++;
        }
        await db.SaveChangesAsync();

        if (added == 0) TempData["Error"] = "Niciunul dintre produsele acestei comenzi nu mai este disponibil.";
        else TempData["Success"] = added < order.Items.Count
            ? "Am pus în coș produsele care mai sunt disponibile."
            : "Produsele comenzii au fost adăugate în coș.";
        return RedirectToAction("Index", "Cart");
    }

    // ---------- Administrare (doar Admin) ----------

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Manage(OrderStatus? status)
    {
        var query = db.Orders.Include(o => o.User).Include(o => o.Items).Include(o => o.DeliveryMethod).AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status);

        var counts = await db.Orders.GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        return View(new AdminOrdersViewModel
        {
            Orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(),
            Status = status,
            Counts = counts.ToDictionary(c => c.Key, c => c.Count)
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? returnUrl)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (order.Status == OrderStatus.Anulata && status != OrderStatus.Anulata)
        {
            TempData["Error"] = "O comandă anulată nu mai poate fi reactivată.";
        }
        else if (order.Status != status)
        {
            if (status == OrderStatus.Anulata) RestoreStock(order);
            order.Status = status;
            await db.SaveChangesAsync();
            TempData["Success"] = $"Comanda #{order.Id} este acum „{status.Label()}”.";
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Manage));
    }

    private static void RestoreStock(Order order)
    {
        foreach (var item in order.Items.Where(i => i.Product != null))
            item.Product!.Stock += item.Quantity;
    }
}
