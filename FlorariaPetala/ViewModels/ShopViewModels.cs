using System.ComponentModel.DataAnnotations;
using FlorariaPetala.Models;

namespace FlorariaPetala.ViewModels;

public class CartViewModel
{
    public List<CartItem> Items { get; set; } = [];
    public List<DeliveryMethod> DeliveryMethods { get; set; } = [];
    public int SelectedDeliveryId { get; set; }
    public OrderTotals Totals { get; set; } = new();
    public bool HasStockProblems => Items.Any(i => i.Quantity > (i.Product?.Stock ?? 0));
}

public class OrderTotals
{
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal DeliveryCost { get; set; }
    public bool FreeDelivery { get; set; }
    public decimal Total => Subtotal - Discount + DeliveryCost;
    public string? DiscountCode { get; set; }
    public int DiscountPercent { get; set; }
}

public class CheckoutViewModel
{
    // Date livrare
    [Required(ErrorMessage = "Introdu numele destinatarului.")]
    [StringLength(80)]
    [Display(Name = "Nume destinatar")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu un număr de telefon.")]
    [RegularExpression(@"^(\+4)?0?7\d{8}$|^0\d{9}$", ErrorMessage = "Număr de telefon invalid (ex. 0721123456).")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu adresa de livrare.")]
    [StringLength(200)]
    [Display(Name = "Adresă (stradă, număr, bloc, apartament)")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu orașul.")]
    [StringLength(60)]
    [Display(Name = "Oraș")]
    public string City { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Data livrării (opțional)")]
    public DateTime? DeliveryDate { get; set; }

    [StringLength(300)]
    [Display(Name = "Mesaj pe card (opțional)")]
    public string? Message { get; set; }

    [Required(ErrorMessage = "Alege modalitatea de livrare.")]
    [Display(Name = "Modalitate de livrare")]
    public int? DeliveryMethodId { get; set; }

    // Date card (simulate, nu se salvează decât ultimele 4 cifre)
    [Required(ErrorMessage = "Introdu numele de pe card.")]
    [StringLength(80)]
    [Display(Name = "Nume pe card")]
    public string CardName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu numărul cardului.")]
    [Display(Name = "Număr card")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu data expirării.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Format LL/AA (ex. 08/28).")]
    [Display(Name = "Expiră (LL/AA)")]
    public string CardExpiry { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introdu codul CVV.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "CVV-ul are 3 cifre.")]
    [Display(Name = "CVV")]
    public string CardCvv { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Cod de reducere")]
    public string? DiscountCode { get; set; }

    // Pentru afișare
    public List<CartItem> Items { get; set; } = [];
    public List<DeliveryMethod> DeliveryMethods { get; set; } = [];
    public OrderTotals Totals { get; set; } = new();
    public string? DiscountMessage { get; set; }
    public bool DiscountOk { get; set; }
}

public class AdminOrdersViewModel
{
    public List<Order> Orders { get; set; } = [];
    public OrderStatus? Status { get; set; }
    public Dictionary<OrderStatus, int> Counts { get; set; } = [];
}
