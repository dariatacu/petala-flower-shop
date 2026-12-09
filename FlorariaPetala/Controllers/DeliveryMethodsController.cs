using FlorariaPetala.Data;
using FlorariaPetala.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
public class DeliveryMethodsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var methods = await db.DeliveryMethods.Include(d => d.Products).OrderBy(d => d.Cost).ToListAsync();
        return View(methods);
    }

    public IActionResult Create() => View("Form", new DeliveryMethod());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeliveryMethod model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        model.Id = 0;
        db.DeliveryMethods.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Modalitatea de livrare „{model.Name}” a fost adăugată.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var method = await db.DeliveryMethods.FindAsync(id);
        return method is null ? NotFound() : View("Form", method);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DeliveryMethod model)
    {
        var method = await db.DeliveryMethods.FindAsync(id);
        if (method is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", model);

        method.Name = model.Name.Trim();
        method.Cost = model.Cost;
        method.EstimatedTime = model.EstimatedTime?.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Modalitatea de livrare „{method.Name}” a fost actualizată.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var method = await db.DeliveryMethods.Include(d => d.Products).FirstOrDefaultAsync(d => d.Id == id);
        if (method is null) return NotFound();

        var usedByOrders = await db.Orders.AnyAsync(o => o.DeliveryMethodId == id);
        if (method.Products.Count > 0 || usedByOrders)
        {
            TempData["Error"] = $"„{method.Name}” este folosită de produse sau comenzi și nu poate fi ștearsă.";
            return RedirectToAction(nameof(Index));
        }

        db.DeliveryMethods.Remove(method);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Modalitatea de livrare „{method.Name}” a fost ștearsă.";
        return RedirectToAction(nameof(Index));
    }
}
