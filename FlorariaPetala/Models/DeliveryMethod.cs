using System.ComponentModel.DataAnnotations;

namespace FlorariaPetala.Models;

public class DeliveryMethod
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele este obligatoriu.")]
    [StringLength(60)]
    [Display(Name = "Nume")]
    public string Name { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Costul trebuie să fie între 0 și 1000 lei.")]
    [Display(Name = "Cost (lei)")]
    public decimal Cost { get; set; }

    [StringLength(60)]
    [Display(Name = "Timp estimat")]
    public string? EstimatedTime { get; set; }

    // Ridicarea din florărie se face în ziua comenzii (nu se salvează în baza de date).
    public bool IsPickup => Name.StartsWith("Ridicare", StringComparison.OrdinalIgnoreCase);

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
