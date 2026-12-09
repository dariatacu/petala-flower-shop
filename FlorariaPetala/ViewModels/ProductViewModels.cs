using System.ComponentModel.DataAnnotations;
using FlorariaPetala.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FlorariaPetala.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele produsului este obligatoriu.")]
    [StringLength(100, ErrorMessage = "Maxim 100 de caractere.")]
    [Display(Name = "Nume")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(2000, ErrorMessage = "Maxim 2000 de caractere.")]
    [Display(Name = "Descriere")]
    public string Description { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Maxim 2000 de caractere.")]
    [Display(Name = "Specificații (câte una pe linie, „Cheie: Valoare”)")]
    public string? Specifications { get; set; }

    [Required(ErrorMessage = "Prețul este obligatoriu.")]
    [Range(0.01, 100000, ErrorMessage = "Prețul trebuie să fie între 0,01 și 100.000 lei.")]
    [Display(Name = "Preț (lei)")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Stocul este obligatoriu.")]
    [Range(0, 100000, ErrorMessage = "Stocul trebuie să fie între 0 și 100.000.")]
    [Display(Name = "Stoc (bucăți)")]
    public int Stock { get; set; }

    [StringLength(150, ErrorMessage = "Maxim 150 de caractere.")]
    [Display(Name = "Mesaj pentru clienți când nu e în stoc (opțional)")]
    public string? StockNote { get; set; }

    [Required(ErrorMessage = "Alege o categorie.")]
    [Display(Name = "Categorie")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Alege un furnizor.")]
    [Display(Name = "Furnizor")]
    public int? SupplierId { get; set; }

    [Required(ErrorMessage = "Alege o modalitate de livrare.")]
    [Display(Name = "Modalitate de livrare")]
    public int? DeliveryMethodId { get; set; }

    [Display(Name = "Imagine")]
    public IFormFile? Image { get; set; }

    public string? ExistingImageUrl { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = [];
    public IEnumerable<SelectListItem> Suppliers { get; set; } = [];
    public IEnumerable<SelectListItem> DeliveryMethods { get; set; } = [];
}

public class CatalogViewModel
{
    public List<Product> Products { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? Search { get; set; }
    public string Sort { get; set; } = "nou";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}

public class HomeViewModel
{
    public List<Product> NewProducts { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
}

public class AdminProductListViewModel
{
    public List<Product> Products { get; set; } = [];
    public string? Search { get; set; }
    public string? StockFilter { get; set; }   // null = toate, "epuizat", "mic"
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }
    public int TotalCount { get; set; }
}
