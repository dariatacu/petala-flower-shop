using System.ComponentModel.DataAnnotations;

namespace FlorariaPetala.Models;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele categoriei este obligatoriu.")]
    [StringLength(60)]
    [Display(Name = "Nume")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Descriere")]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
