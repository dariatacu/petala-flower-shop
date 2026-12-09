using FlorariaPetala.Data;
using FlorariaPetala.Models;
using FlorariaPetala.Services;
using FlorariaPetala.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

public class ProductsController(ApplicationDbContext db, ImageStorage images) : Controller
{
    private const int PageSize = 12;

    // ---------- Partea publică: catalog și detalii ----------

    public async Task<IActionResult> Index(int? categoryId, string? search, string sort = "nou", int page = 1)
    {
        var query = db.Products.Include(p => p.Category).AsQueryable();

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term)
                                     || p.Description.ToLower().Contains(term)
                                     || p.Category!.Name.ToLower().Contains(term));
        }

        // Produsele epuizate apar mereu la final, indiferent de sortarea aleasă.
        var inStockFirst = query.OrderBy(p => p.Stock <= 0);
        query = sort switch
        {
            "pret-asc" => inStockFirst.ThenBy(p => p.Price),
            "pret-desc" => inStockFirst.ThenByDescending(p => p.Price),
            "nume" => inStockFirst.ThenBy(p => p.Name),
            _ => inStockFirst.ThenByDescending(p => p.CreatedAt)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var model = new CatalogViewModel
        {
            Products = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Categories = await db.Categories.Include(c => c.Products).OrderBy(c => c.Name).ToListAsync(),
            CategoryId = categoryId,
            Search = search,
            Sort = sort,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total
        };
        model.CategoryName = model.Categories.FirstOrDefault(c => c.Id == categoryId)?.Name;
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Include(p => p.DeliveryMethod)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        ViewBag.Related = await db.Products
            .Where(p => p.CategoryId == product.CategoryId && p.Id != id)
            .OrderByDescending(p => p.Stock > 0).ThenByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        return View(product);
    }

    // ---------- Partea de administrare (doar Admin) ----------

    public const int LowStockLimit = 5;

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Manage(string? search, string? stoc)
    {
        var query = db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Include(p => p.DeliveryMethod)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term));
        }

        query = stoc switch
        {
            "epuizat" => query.Where(p => p.Stock <= 0),
            "mic" => query.Where(p => p.Stock > 0 && p.Stock <= LowStockLimit),
            _ => query
        };

        return View(new AdminProductListViewModel
        {
            Products = await query.OrderBy(p => p.Category!.Name).ThenBy(p => p.Name).ToListAsync(),
            Search = search,
            StockFilter = stoc,
            TotalCount = await db.Products.CountAsync(),
            OutOfStockCount = await db.Products.CountAsync(p => p.Stock <= 0),
            LowStockCount = await db.Products.CountAsync(p => p.Stock > 0 && p.Stock <= LowStockLimit)
        });
    }

    // Modificare rapidă a stocului direct din tabelul de administrare.
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> UpdateStock(int id, int stock, string? returnUrl)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        if (stock < 0 || stock > 100000)
        {
            TempData["Error"] = "Stocul trebuie să fie între 0 și 100.000.";
        }
        else
        {
            var wasOut = product.IsOutOfStock;
            product.Stock = stock;
            // Când produsul revine în stoc, mesajul de indisponibilitate nu mai are sens.
            if (stock > 0) product.StockNote = null;
            await db.SaveChangesAsync();

            TempData["Success"] = stock == 0
                ? $"„{product.Name}” este acum marcat ca epuizat pe site."
                : wasOut
                    ? $"„{product.Name}” este din nou disponibil ({stock} buc.)."
                    : $"Stocul pentru „{product.Name}” este acum {stock} buc.";
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel();
        await FillSelectListsAsync(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        var imageError = images.Validate(model.Image);
        if (imageError is not null) ModelState.AddModelError(nameof(model.Image), imageError);

        if (!ModelState.IsValid)
        {
            await FillSelectListsAsync(model);
            return View("Form", model);
        }

        var product = new Product();
        MapToEntity(model, product);
        if (model.Image is { Length: > 0 })
            product.ImageUrl = await images.SaveAsync(model.Image);

        db.Products.Add(product);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Produsul „{product.Name}” a fost adăugat.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Specifications = product.Specifications,
            Price = product.Price,
            Stock = product.Stock,
            StockNote = product.StockNote,
            CategoryId = product.CategoryId,
            SupplierId = product.SupplierId,
            DeliveryMethodId = product.DeliveryMethodId,
            ExistingImageUrl = product.ImageUrl
        };
        await FillSelectListsAsync(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var imageError = images.Validate(model.Image);
        if (imageError is not null) ModelState.AddModelError(nameof(model.Image), imageError);

        if (!ModelState.IsValid)
        {
            model.ExistingImageUrl = product.ImageUrl;
            await FillSelectListsAsync(model);
            return View("Form", model);
        }

        MapToEntity(model, product);
        if (model.Image is { Length: > 0 })
        {
            images.Delete(product.ImageUrl);
            product.ImageUrl = await images.SaveAsync(model.Image);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = $"Produsul „{product.Name}” a fost actualizat.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        // Scoatem produsul din coșuri și wishlist-uri; comenzile vechi îl păstrează după nume.
        db.CartItems.RemoveRange(db.CartItems.Where(c => c.ProductId == id));
        db.WishlistItems.RemoveRange(db.WishlistItems.Where(w => w.ProductId == id));
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        images.Delete(product.ImageUrl);

        TempData["Success"] = $"Produsul „{product.Name}” a fost șters.";
        return RedirectToAction(nameof(Manage));
    }

    private static void MapToEntity(ProductFormViewModel model, Product product)
    {
        product.Name = model.Name.Trim();
        product.Description = model.Description.Trim();
        product.Specifications = model.Specifications?.Trim();
        product.Price = model.Price;
        product.Stock = model.Stock;
        product.StockNote = string.IsNullOrWhiteSpace(model.StockNote) ? null : model.StockNote.Trim();
        product.CategoryId = model.CategoryId!.Value;
        product.SupplierId = model.SupplierId!.Value;
        product.DeliveryMethodId = model.DeliveryMethodId!.Value;
    }

    private async Task FillSelectListsAsync(ProductFormViewModel model)
    {
        model.Categories = await db.Categories.OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();
        model.Suppliers = await db.Suppliers.OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToListAsync();
        var methods = await db.DeliveryMethods.OrderBy(d => d.Cost).ToListAsync();
        model.DeliveryMethods = methods
            .Select(d => new SelectListItem($"{d.Name} ({Format.Price(d.Cost)})", d.Id.ToString())).ToList();
    }
}
