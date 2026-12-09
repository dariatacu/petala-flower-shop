using System.ComponentModel.DataAnnotations;

namespace FlorariaPetala.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Introdu adresa de email.")]
    [EmailAddress(ErrorMessage = "Adresă de email invalidă.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu parola.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parolă")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Introdu numele complet.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Numele trebuie să aibă între 3 și 80 de caractere.")]
    [Display(Name = "Nume complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu adresa de email.")]
    [EmailAddress(ErrorMessage = "Adresă de email invalidă.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu o parolă.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola trebuie să aibă cel puțin 6 caractere.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parolă")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirmă parola.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Parolele nu coincid.")]
    [Display(Name = "Confirmă parola")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
