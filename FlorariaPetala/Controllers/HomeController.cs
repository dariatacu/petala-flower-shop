using System.Diagnostics;
using FlorariaPetala.Data;
using FlorariaPetala.Models;
using FlorariaPetala.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            NewProducts = await db.Products
                .Include(p => p.Category)
                .Where(p => p.Stock > 0)
                .OrderByDescending(p => p.CreatedAt)
                .Take(8)
                .ToListAsync(),
            Categories = await db.Categories
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
