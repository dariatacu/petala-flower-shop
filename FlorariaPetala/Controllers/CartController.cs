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
public class CartController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ShopService shop) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    // ---------- Coșul ----------

    public async Task<IActionResult> Index(int? deliveryId)
    {
        var items = await shop.GetCartAsync(UserId);
        var methods = await db.DeliveryMethods.OrderBy(d => d.Cost).ToListAsync();
        var selected = methods.FirstOrDefault(m => m.Id == deliveryId)
                       ?? methods.FirstOrDefault(m => m.Id == ShopService.SuggestedDeliveryId(items))
                       ?? methods.FirstOrDefault();

        return View(new CartViewModel
        {
            Items = items,
            DeliveryMethods = methods,
            SelectedDeliveryId = selected?.Id ?? 0,
            Totals = ShopService.Calculate(items, selected, null)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var product = await db.Products.FindAsync(productId);
        if (product is null) return NotFound();
        quantity = Math.Max(1, quantity);

        var item = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == UserId && c.ProductId == productId);
        var alreadyInCart = item?.Quantity ?? 0;

        if (product.Stock == 0)
        {
            TempData["Error"] = $"„{product.Name}” nu mai este în stoc.";
        }
        else if (alreadyInCart >= product.Stock)
        {
            TempData["Error"] = $"Ai deja în coș toate cele {product.Stock} bucăți disponibile din „{product.Name}”.";
        }
        else
        {
            var newQty = Math.Min(alreadyInCart + quantity, product.Stock);
            if (item is null)
                db.CartItems.Add(new CartItem { UserId = UserId, ProductId = productId, Quantity = newQty });
            else
                item.Quantity = newQty;
            await db.SaveChangesAsync();

            TempData["Success"] = newQty - alreadyInCart < quantity
                ? $"Am adăugat doar {newQty - alreadyInCart} buc. din „{product.Name}” (atât mai e în stoc)."
                : $"„{product.Name}” a fost adăugat în coș.";
            TempData["CartLink"] = true;
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity, int? deliveryId)
    {
        var item = await db.CartItems.Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (item?.Product is null) return NotFound();

        if (quantity <= 0)
        {
            db.CartItems.Remove(item);
            TempData["Success"] = $"„{item.Product.Name}” a fost scos din coș.";
        }
        else
        {
            item.Quantity = Math.Min(quantity, Math.Max(item.Product.Stock, 1));
            if (quantity > item.Product.Stock)
                TempData["Error"] = $"Din „{item.Product.Name}” mai sunt doar {item.Product.Stock} bucăți în stoc.";
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { deliveryId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, int? deliveryId)
    {
        var item = await db.CartItems.Include(c => c.Product).FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (item is null) return NotFound();
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = $"„{item.Product?.Name}” a fost scos din coș.";
        return RedirectToAction(nameof(Index), new { deliveryId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToWishlist(int id)
    {
        var item = await db.CartItems.Include(c => c.Product).FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (item is null) return NotFound();

        if (!await db.WishlistItems.AnyAsync(w => w.UserId == UserId && w.ProductId == item.ProductId))
            db.WishlistItems.Add(new WishlistItem { UserId = UserId, ProductId = item.ProductId });
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = $"„{item.Product?.Name}” a fost mutat la favorite.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Checkout ----------

    [HttpGet]
    public async Task<IActionResult> Checkout(int? deliveryId)
    {
        var items = await shop.GetCartAsync(UserId);
        if (items.Count == 0) return RedirectToAction(nameof(Index));

        var user = await userManager.GetUserAsync(User);
        // Pre-completăm cu datele din ultima comandă, dacă există.
        var last = await db.Orders.Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAt).FirstOrDefaultAsync();

        var model = new CheckoutViewModel
        {
            RecipientName = last?.RecipientName ?? user?.FullName ?? string.Empty,
            Phone = last?.Phone ?? string.Empty,
            Address = last?.Address ?? string.Empty,
            City = last?.City ?? string.Empty,
            CardName = user?.FullName ?? string.Empty,
            DeliveryMethodId = deliveryId ?? ShopService.SuggestedDeliveryId(items)
        };
        await FillCheckoutAsync(model, items);
        return View(model);
    }

    // Butonul „Aplică” trimite formularul cu applyDiscount=true: recalculăm totalul fără să plasăm comanda.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, bool applyDiscount = false)
    {
        var items = await shop.GetCartAsync(UserId);
        if (items.Count == 0) return RedirectToAction(nameof(Index));

        if (applyDiscount)
        {
            ModelState.Clear();
            await FillCheckoutAsync(model, items);
            return View(model);
        }

        // Validări suplimentare
        var digits = new string((model.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (!string.IsNullOrEmpty(model.CardNumber) && (digits.Length != 16 || !LuhnValid(digits)))
            ModelState.AddModelError(nameof(model.CardNumber), "Număr de card invalid (16 cifre). Pentru test folosește 4242 4242 4242 4242.");

        if (ModelState.GetFieldValidationState(nameof(model.CardExpiry)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && !string.IsNullOrEmpty(model.CardExpiry) && CardExpired(model.CardExpiry))
            ModelState.AddModelError(nameof(model.CardExpiry), "Cardul este expirat.");

        if (model.DeliveryDate.HasValue && model.DeliveryDate.Value.Date < DateTime.Today)
            ModelState.AddModelError(nameof(model.DeliveryDate), "Data livrării nu poate fi în trecut.");

        var delivery = await db.DeliveryMethods.FindAsync(model.DeliveryMethodId ?? 0);
        if (delivery?.IsPickup == true)
        {
            model.DeliveryDate = DateTime.Today;   // ridicarea se face azi, indiferent ce s-a trimis
            ModelState.Remove(nameof(model.DeliveryDate));
        }
        if (delivery is null && model.DeliveryMethodId.HasValue)
            ModelState.AddModelError(nameof(model.DeliveryMethodId), "Modalitate de livrare invalidă.");

        foreach (var item in items.Where(i => i.Quantity > (i.Product?.Stock ?? 0)))
            ModelState.AddModelError(string.Empty, item.Product!.Stock == 0
                ? $"„{item.Product.Name}” nu mai este în stoc. Scoate-l din coș."
                : $"Din „{item.Product.Name}” mai sunt doar {item.Product.Stock} bucăți. Modifică cantitatea din coș.");

        var subtotal = items.Sum(i => i.Product!.Price * i.Quantity);
        var (discount, discountError) = await shop.FindDiscountAsync(model.DiscountCode, subtotal);
        if (discountError is not null)
            ModelState.AddModelError(nameof(model.DiscountCode), discountError);

        if (!ModelState.IsValid)
        {
            await FillCheckoutAsync(model, items);
            return View(model);
        }

        var totals = ShopService.Calculate(items, delivery, discount);
        var order = new Order
        {
            UserId = UserId,
            RecipientName = model.RecipientName.Trim(),
            Phone = model.Phone.Trim(),
            Address = model.Address.Trim(),
            City = model.City.Trim(),
            DeliveryDate = model.DeliveryDate,
            Message = model.Message?.Trim(),
            DeliveryMethodId = delivery!.Id,
            CardLast4 = digits[^4..],
            DiscountCode = discount?.Code,
            Subtotal = totals.Subtotal,
            Discount = totals.Discount,
            DeliveryCost = totals.DeliveryCost,
            Total = totals.Total,
            Items = items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.Product!.Name,
                UnitPrice = i.Product.Price,
                Quantity = i.Quantity
            }).ToList()
        };

        // Comanda, scăderea stocului și golirea coșului se fac într-o singură tranzacție.
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var item in items) item.Product!.Stock -= item.Quantity;
        db.Orders.Add(order);
        db.CartItems.RemoveRange(items);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["OrderPlaced"] = true;
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    private async Task FillCheckoutAsync(CheckoutViewModel model, List<CartItem> items)
    {
        model.Items = items;
        model.DeliveryMethods = await db.DeliveryMethods.OrderBy(d => d.Cost).ToListAsync();
        var delivery = model.DeliveryMethods.FirstOrDefault(d => d.Id == model.DeliveryMethodId);

        // La ridicare din florărie, data este automat ziua de astăzi.
        if (delivery?.IsPickup == true)
        {
            model.DeliveryDate = DateTime.Today;
            ModelState.Remove(nameof(model.DeliveryDate));
        }

        var subtotal = items.Sum(i => (i.Product?.Price ?? 0) * i.Quantity);
        var (discount, error) = await shop.FindDiscountAsync(model.DiscountCode, subtotal);
        model.Totals = ShopService.Calculate(items, delivery, discount);

        if (!string.IsNullOrWhiteSpace(model.DiscountCode))
        {
            model.DiscountOk = discount is not null;
            model.DiscountMessage = discount is not null
                ? $"Cod aplicat: {discount.Description}."
                : error;
        }
    }

    private static bool LuhnValid(string digits)
    {
        var sum = 0;
        var alt = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var n = digits[i] - '0';
            if (alt) { n *= 2; if (n > 9) n -= 9; }
            sum += n;
            alt = !alt;
        }
        return sum % 10 == 0;
    }

    private static bool CardExpired(string expiry)
    {
        var parts = expiry.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var m) || !int.TryParse(parts[1], out var y)) return true;
        var lastDay = new DateTime(2000 + y, m, 1).AddMonths(1);
        return lastDay <= DateTime.Today;
    }
}
