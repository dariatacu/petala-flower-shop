using FlorariaPetala.Data;
using FlorariaPetala.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

public class CategoriesController(ApplicationDbContext db) : Controller
{
    // Pagină publică: toate categoriile, cu numărul de produse.
    public async Task<IActionResult> Index()
    {
        var categories = await db.Categories.Include(c => c.Products).OrderBy(c => c.Name).ToListAsync();
        return View(categories);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Manage()
    {
        var categories = await db.Categories.Include(c => c.Products).OrderBy(c => c.Name).ToListAsync();
        return View(categories);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public IActionResult Create() => View("Form", new Category());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create(Category model)
    {
        await ValidateUniqueNameAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        db.Categories.Add(new Category { Name = model.Name.Trim(), Description = model.Description?.Trim() });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Categoria „{model.Name}” a fost adăugată.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);
        return category is null ? NotFound() : View("Form", category);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();

        model.Id = id;
        await ValidateUniqueNameAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        category.Name = model.Name.Trim();
        category.Description = model.Description?.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Categoria „{category.Name}” a fost actualizată.";
        return RedirectToAction(nameof(Manage));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();

        if (category.Products.Count > 0)
        {
            TempData["Error"] = $"Categoria „{category.Name}” are {category.Products.Count} produse. Mută sau șterge produsele întâi.";
            return RedirectToAction(nameof(Manage));
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Categoria „{category.Name}” a fost ștearsă.";
        return RedirectToAction(nameof(Manage));
    }

    private async Task ValidateUniqueNameAsync(Category model)
    {
        var name = model.Name?.Trim().ToLower() ?? string.Empty;
        if (await db.Categories.AnyAsync(c => c.Id != model.Id && c.Name.ToLower() == name))
            ModelState.AddModelError(nameof(Category.Name), "Există deja o categorie cu acest nume.");
    }
}
