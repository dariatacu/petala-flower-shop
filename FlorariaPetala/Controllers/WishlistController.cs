using FlorariaPetala.Data;
using FlorariaPetala.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

[Authorize]
public class WishlistController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        var items = await db.WishlistItems
            .Include(w => w.Product).ThenInclude(p => p!.Category)
            .Where(w => w.UserId == UserId)
            .OrderByDescending(w => w.AddedAt)
            .ToListAsync();
        return View(items);
    }

    // Adaugă produsul în favorite sau îl scoate, dacă e deja acolo.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl)
    {
        var product = await db.Products.FindAsync(productId);
        if (product is null) return NotFound();

        var existing = await db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == UserId && w.ProductId == productId);
        if (existing is null)
        {
            db.WishlistItems.Add(new WishlistItem { UserId = UserId, ProductId = productId });
            TempData["Success"] = $"„{product.Name}” a fost adăugat la favorite.";
        }
        else
        {
            db.WishlistItems.Remove(existing);
            TempData["Success"] = $"„{product.Name}” a fost scos din favorite.";
        }
        await db.SaveChangesAsync();
        return Back(returnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        var item = await db.WishlistItems.Include(w => w.Product)
            .FirstOrDefaultAsync(w => w.UserId == UserId && w.ProductId == productId);
        if (item?.Product is null) return NotFound();

        if (item.Product.Stock == 0)
        {
            TempData["Error"] = $"„{item.Product.Name}” nu mai este în stoc.";
            return RedirectToAction(nameof(Index));
        }

        var cartItem = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == UserId && c.ProductId == productId);
        if (cartItem is null)
            db.CartItems.Add(new CartItem { UserId = UserId, ProductId = productId, Quantity = 1 });
        else
            cartItem.Quantity = Math.Min(cartItem.Quantity + 1, item.Product.Stock);

        db.WishlistItems.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = $"„{item.Product.Name}” a fost mutat în coș.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Back(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
}
