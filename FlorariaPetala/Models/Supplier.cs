using System.ComponentModel.DataAnnotations;

namespace FlorariaPetala.Models;

public class Supplier
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele furnizorului este obligatoriu.")]
    [StringLength(80)]
    [Display(Name = "Nume")]
    public string Name { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Oraș / țară")]
    public string? Location { get; set; }

    [Phone(ErrorMessage = "Număr de telefon invalid.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Adresă de email invalidă.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
