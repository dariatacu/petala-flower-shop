using FlorariaPetala.Data;
using FlorariaPetala.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
public class SuppliersController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var suppliers = await db.Suppliers.Include(s => s.Products).OrderBy(s => s.Name).ToListAsync();
        return View(suppliers);
    }

    public IActionResult Create() => View("Form", new Supplier());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Supplier model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        model.Id = 0;
        db.Suppliers.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Furnizorul „{model.Name}” a fost adăugat.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var supplier = await db.Suppliers.FindAsync(id);
        return supplier is null ? NotFound() : View("Form", supplier);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Supplier model)
    {
        var supplier = await db.Suppliers.FindAsync(id);
        if (supplier is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", model);

        supplier.Name = model.Name.Trim();
        supplier.Location = model.Location?.Trim();
        supplier.Phone = model.Phone?.Trim();
        supplier.Email = model.Email?.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Furnizorul „{supplier.Name}” a fost actualizat.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await db.Suppliers.Include(s => s.Products).FirstOrDefaultAsync(s => s.Id == id);
        if (supplier is null) return NotFound();

        if (supplier.Products.Count > 0)
        {
            TempData["Error"] = $"Furnizorul „{supplier.Name}” are {supplier.Products.Count} produse asociate și nu poate fi șters.";
            return RedirectToAction(nameof(Index));
        }

        db.Suppliers.Remove(supplier);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Furnizorul „{supplier.Name}” a fost șters.";
        return RedirectToAction(nameof(Index));
    }
}
