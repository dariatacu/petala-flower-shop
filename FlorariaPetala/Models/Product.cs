namespace FlorariaPetala.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Specificații, câte una pe linie, în format "Cheie: Valoare"
    public string? Specifications { get; set; }

    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string? ImageUrl { get; set; }

    // Mesaj afișat clienților când produsul nu e în stoc (ex. „Revine în stoc pe 20 noiembrie”).
    public string? StockNote { get; set; }

    public bool IsOutOfStock => Stock <= 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public int DeliveryMethodId { get; set; }
    public DeliveryMethod? DeliveryMethod { get; set; }

    public IEnumerable<KeyValuePair<string, string>> SpecificationList =>
        (Specifications ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line =>
            {
                var idx = line.IndexOf(':');
                return idx > 0
                    ? new KeyValuePair<string, string>(line[..idx].Trim(), line[(idx + 1)..].Trim())
                    : new KeyValuePair<string, string>(line, string.Empty);
            });
}
