namespace FlorariaPetala.Models;

// Entități folosite în Raportarea II (wishlist, coș, comenzi).
// Sunt definite de acum ca baza de date să nu trebuiască recreată mai târziu.

public class WishlistItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class CartItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; } = 1;
}

public enum OrderStatus
{
    Plasata,
    InPregatire,
    Expediata,
    Livrata,
    Anulata
}

public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Plasata;

    public string RecipientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime? DeliveryDate { get; set; }

    public int DeliveryMethodId { get; set; }
    public DeliveryMethod? DeliveryMethod { get; set; }

    public string CardLast4 { get; set; } = string.Empty;
    public string? DiscountCode { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal DeliveryCost { get; set; }
    public decimal Total { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class DiscountCode
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Percent { get; set; }
    public decimal MinOrderValue { get; set; }
    public bool IsActive { get; set; } = true;
}
