using FlorariaPetala.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<DeliveryMethod> DeliveryMethods => Set<DeliveryMethod>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<DiscountCode> DiscountCodes => Set<DiscountCode>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Product>().Property(p => p.Name).HasMaxLength(100).IsRequired();
        builder.Entity<Product>().Property(p => p.Description).HasMaxLength(2000).IsRequired();
        builder.Entity<Product>().Property(p => p.StockNote).HasMaxLength(150);

        builder.Entity<Product>().HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Product>().HasOne(p => p.Supplier).WithMany(s => s.Products)
            .HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Product>().HasOne(p => p.DeliveryMethod).WithMany(d => d.Products)
            .HasForeignKey(p => p.DeliveryMethodId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<WishlistItem>().HasIndex(w => new { w.UserId, w.ProductId }).IsUnique();
        builder.Entity<CartItem>().HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();

        builder.Entity<OrderItem>().HasOne(i => i.Product).WithMany()
            .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Order>().HasOne(o => o.DeliveryMethod).WithMany()
            .HasForeignKey(o => o.DeliveryMethodId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DiscountCode>().HasIndex(d => d.Code).IsUnique();

        // Data livrării e doar o zi din calendar (fără oră), deci coloană de tip "date".
        builder.Entity<Order>().Property(o => o.DeliveryDate).HasColumnType("date");

        // Toate sumele de bani: numeric(10,2), adică maxim 2 zecimale.
        foreach (var property in builder.Model.GetEntityTypes()
                     .SelectMany(t => t.GetProperties())
                     .Where(p => p.ClrType == typeof(decimal)))
        {
            property.SetPrecision(10);
            property.SetScale(2);
        }

        // Statusul comenzii se salvează ca text ("Plasata", "Livrata"...), nu ca număr, ca să fie ușor de citit în pgAdmin.
        builder.Entity<Order>().Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

        // ---------- Denumiri în română în baza de date ----------
        // Codul C# rămâne în engleză; doar tabelele și coloanele din PostgreSQL primesc nume românești.
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            if (TableNames.TryGetValue(entity.ClrType, out var table))
                entity.SetTableName(table);

            foreach (var property in entity.GetProperties())
            {
                var key = $"{entity.ClrType.Name}.{property.Name}";
                if (ColumnOverrides.TryGetValue(key, out var column) || ColumnNames.TryGetValue(property.Name, out column))
                    property.SetColumnName(column);
            }
        }
    }

    private static readonly Dictionary<Type, string> TableNames = new()
    {
        [typeof(Product)] = "Produse",
        [typeof(Category)] = "Categorii",
        [typeof(Supplier)] = "Furnizori",
        [typeof(DeliveryMethod)] = "ModalitatiLivrare",
        [typeof(WishlistItem)] = "Favorite",
        [typeof(CartItem)] = "CosCumparaturi",
        [typeof(Order)] = "Comenzi",
        [typeof(OrderItem)] = "ProduseComanda",
        [typeof(DiscountCode)] = "CoduriReducere",
        // Tabelele pentru conturi (ASP.NET Identity)
        [typeof(ApplicationUser)] = "Utilizatori",
        [typeof(IdentityRole)] = "Roluri",
        [typeof(IdentityUserRole<string>)] = "UtilizatoriRoluri",
        [typeof(IdentityUserClaim<string>)] = "DrepturiUtilizatori",
        [typeof(IdentityRoleClaim<string>)] = "DrepturiRoluri",
        [typeof(IdentityUserLogin<string>)] = "AutentificariExterne",
        [typeof(IdentityUserToken<string>)] = "TokenuriUtilizatori",
    };

    // Același nume de proprietate primește același nume de coloană în toate tabelele.
    private static readonly Dictionary<string, string> ColumnNames = new()
    {
        ["Name"] = "Nume",
        ["Description"] = "Descriere",
        ["Location"] = "Localitate",
        ["Phone"] = "Telefon",
        ["Cost"] = "Cost",
        ["EstimatedTime"] = "TimpEstimat",
        ["Specifications"] = "Specificatii",
        ["Price"] = "Pret",
        ["Stock"] = "Stoc",
        ["ImageUrl"] = "Imagine",
        ["StockNote"] = "MesajStoc",
        ["CreatedAt"] = "DataAdaugarii",
        ["CategoryId"] = "CategorieId",
        ["SupplierId"] = "FurnizorId",
        ["DeliveryMethodId"] = "ModalitateLivrareId",
        ["UserId"] = "UtilizatorId",
        ["ProductId"] = "ProdusId",
        ["RoleId"] = "RolId",
        ["AddedAt"] = "DataAdaugarii",
        ["Quantity"] = "Cantitate",
        ["Status"] = "Status",
        ["RecipientName"] = "NumeDestinatar",
        ["Address"] = "Adresa",
        ["City"] = "Oras",
        ["Message"] = "MesajCard",
        ["DeliveryDate"] = "DataLivrarii",
        ["CardLast4"] = "UltimeleCifreCard",
        ["DiscountCode"] = "CodReducere",
        ["Subtotal"] = "Subtotal",
        ["Discount"] = "Reducere",
        ["DeliveryCost"] = "CostLivrare",
        ["Total"] = "Total",
        ["OrderId"] = "ComandaId",
        ["ProductName"] = "NumeProdus",
        ["UnitPrice"] = "PretUnitar",
        ["Code"] = "Cod",
        ["Percent"] = "Procent",
        ["MinOrderValue"] = "ValoareMinimaComanda",
        ["IsActive"] = "Activ",
        // Utilizatori și roluri (Identity)
        ["FullName"] = "NumeComplet",
        ["UserName"] = "NumeUtilizator",
        ["NormalizedUserName"] = "NumeUtilizatorNormalizat",
        ["NormalizedEmail"] = "EmailNormalizat",
        ["EmailConfirmed"] = "EmailConfirmat",
        ["PasswordHash"] = "ParolaHash",
        ["SecurityStamp"] = "AmprentaSecuritate",
        ["ConcurrencyStamp"] = "AmprentaConcurenta",
        ["PhoneNumber"] = "Telefon",
        ["PhoneNumberConfirmed"] = "TelefonConfirmat",
        ["TwoFactorEnabled"] = "AutentificareDoiFactori",
        ["LockoutEnd"] = "BlocatPanaLa",
        ["LockoutEnabled"] = "BlocareActivata",
        ["AccessFailedCount"] = "IncercariEsuate",
        ["NormalizedName"] = "NumeNormalizat",
        ["ClaimType"] = "TipDrept",
        ["ClaimValue"] = "ValoareDrept",
        ["LoginProvider"] = "Furnizor",
        ["ProviderKey"] = "CheieFurnizor",
        ["ProviderDisplayName"] = "NumeAfisareFurnizor",
        ["Value"] = "Valoare",
    };

    // Excepții, unde aceeași proprietate are alt sens într-un anumit tabel.
    private static readonly Dictionary<string, string> ColumnOverrides = new()
    {
        ["Order.CreatedAt"] = "DataComenzii",
    };
}
