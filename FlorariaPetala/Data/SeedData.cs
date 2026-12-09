using FlorariaPetala.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlorariaPetala.Data;

public static class SeedData
{
    public const string AdminRole = "Admin";
    public const string ClientRole = "Client";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.EnsureCreatedAsync();

        // Actualizare de structură pentru baze create înainte de adăugarea mesajului de stoc.
        // EnsureCreated nu modifică o bază existentă, așa că adăugăm coloana dacă lipsește.
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"Produse\" ADD COLUMN IF NOT EXISTS \"MesajStoc\" character varying(150) NULL;");

        foreach (var role in new[] { AdminRole, ClientRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureUserAsync(userManager, "admin@petala.ro", "Admin123!", "Administrator Petală", AdminRole);
        await EnsureUserAsync(userManager, "client@petala.ro", "Client123!", "Ana Popescu", ClientRole);

        if (await db.Products.AnyAsync()) return;

        var buchete = new Category { Name = "Buchete", Description = "Buchete proaspete, aranjate manual pentru orice ocazie." };
        var trandafiri = new Category { Name = "Trandafiri", Description = "Trandafiri clasici, în buchete de la 7 la 101 fire." };
        var cutii = new Category { Name = "Aranjamente în cutie", Description = "Flori așezate în cutii elegante, gata de oferit." };
        var ghiveci = new Category { Name = "Plante în ghiveci", Description = "Plante care rămân frumoase luni sau ani de zile." };
        var cosuri = new Category { Name = "Coșuri și cadouri", Description = "Coșuri cu flori, dulciuri și mici surprize." };
        db.Categories.AddRange(buchete, trandafiri, cutii, ghiveci, cosuri);

        var olanda = new Supplier { Name = "Flora Holland Import", Location = "Aalsmeer, Olanda", Phone = "+31 297 390 000", Email = "comenzi@florahollandimport.nl" };
        var sera = new Supplier { Name = "Sera Verde Prahova", Location = "Ploiești, România", Phone = "0244 555 120", Email = "contact@seraverde.ro" };
        var gradina = new Supplier { Name = "Grădina Bunicii", Location = "Cluj-Napoca, România", Phone = "0264 444 210", Email = "salut@gradinabunicii.ro" };
        db.Suppliers.AddRange(olanda, sera, gradina);

        var curier = new DeliveryMethod { Name = "Curier standard", Cost = 19.99m, EstimatedTime = "24–48 de ore" };
        var express = new DeliveryMethod { Name = "Livrare express", Cost = 34.99m, EstimatedTime = "În aceeași zi" };
        var ridicare = new DeliveryMethod { Name = "Ridicare din florărie", Cost = 0m, EstimatedTime = "În 2 ore de la comandă" };
        db.DeliveryMethods.AddRange(curier, express, ridicare);

        Product P(string name, string img, decimal price, int stock, Category c, Supplier s, DeliveryMethod d, string desc, string specs, int daysAgo, string? stockNote = null) => new()
        {
            StockNote = stockNote,
            Name = name,
            ImageUrl = $"/images/products/{img}.svg",
            Price = price,
            Stock = stock,
            Category = c,
            Supplier = s,
            DeliveryMethod = d,
            Description = desc,
            Specifications = specs,
            CreatedAt = DateTime.UtcNow.AddDays(-daysAgo)
        };

        db.Products.AddRange(
            P("Buchet Primăvară Pastel", "buchet-primavara", 189m, 14, buchete, gradina, express,
                "Un buchet delicat cu lalele, frezii și mimoze în nuanțe pastelate. Perfect pentru a aduce primăvara în casă, indiferent de anotimp.",
                "Flori: lalele, frezii, mimoze\nNumăr fire: 21\nÎnălțime: 45 cm\nCulori: roz, galben, alb\nAmbalaj: hârtie kraft", 2),
            P("Buchet Soare de Vară", "buchet-floarea-soarelui", 159m, 10, buchete, sera, curier,
                "Floarea-soarelui, crizanteme galbene și verdeață proaspătă. Un buchet vesel care spune „Mulțumesc!” sau „La mulți ani!”.",
                "Flori: floarea-soarelui, crizanteme\nNumăr fire: 11\nÎnălțime: 55 cm\nCulori: galben, verde\nAmbalaj: hârtie mată", 5),
            P("Buchet Lavandă Provence", "buchet-lavanda", 139m, 18, buchete, gradina, curier,
                "Lavandă parfumată combinată cu eucalipt și flori albe de câmp. Se poate usca și păstra ca decor.",
                "Flori: lavandă, eucalipt, gypsophila\nNumăr fire: 30\nÎnălțime: 40 cm\nCulori: mov, alb, verde\nParfum: intens", 9),
            P("Buchet Bujori Romantici", "buchet-bujori", 249m, 6, buchete, olanda, express,
                "Bujori pufoși în nuanțe de roz, aranjați cu frunze de eucalipt. Florile se deschid treptat timp de 5–7 zile.",
                "Flori: bujori, eucalipt\nNumăr fire: 9\nÎnălțime: 45 cm\nCulori: roz pal, fucsia\nSezon: aprilie – iunie", 1),
            P("Buchet Mireasă Albă", "buchet-mireasa", 329m, 4, buchete, olanda, ridicare,
                "Buchet elegant pentru mirese, cu trandafiri albi, frezii și gypsophila, legat cu panglică de satin.",
                "Flori: trandafiri albi, frezii, gypsophila\nNumăr fire: 25\nDiametru: 30 cm\nPanglică: satin ivoire\nComandă cu: minim 3 zile înainte", 12),
            P("Buchet Câmp Sălbatic", "buchet-camp", 119m, 20, buchete, gradina, curier,
                "Flori de câmp colorate, cu aer rustic: margarete, albăstrele și spice. Simplu și plin de viață.",
                "Flori: margarete, albăstrele, spice decorative\nNumăr fire: 25\nÎnălțime: 40 cm\nCulori: alb, albastru, galben", 20),

            P("7 Trandafiri Roșii", "trandafiri-rosii-7", 99m, 30, trandafiri, sera, curier,
                "Șapte trandafiri roșii clasici, cu tulpină lungă, ambalați simplu și elegant.",
                "Număr fire: 7\nLungime tulpină: 60 cm\nCuloare: roșu\nAmbalaj: hârtie neagră mată", 3),
            P("25 Trandafiri Roșii", "trandafiri-rosii-25", 299m, 12, trandafiri, olanda, express,
                "Un buchet generos de 25 de trandafiri roșii premium din Olanda, gestul romantic suprem.",
                "Număr fire: 25\nLungime tulpină: 70 cm\nCuloare: roșu intens\nSoi: Red Naomi\nAmbalaj: hârtie neagră + panglică", 4),
            P("Trandafiri Roz Pudrat", "trandafiri-roz", 179m, 15, trandafiri, olanda, curier,
                "Cincisprezece trandafiri în nuanță roz pudrat, combinați cu verdeață fină.",
                "Număr fire: 15\nLungime tulpină: 60 cm\nCuloare: roz pudrat\nSoi: Sweet Avalanche", 8),
            P("Trandafiri Albi Eleganți", "trandafiri-albi", 169m, 0, trandafiri, sera, curier,
                "Trandafiri albi, simbolul purității, într-un buchet minimalist.",
                "Număr fire: 15\nLungime tulpină: 60 cm\nCuloare: alb\nSoi: Avalanche", 15,
                "Așteptăm un nou transport de trandafiri albi săptămâna viitoare."),
            P("101 Trandafiri Roșii", "trandafiri-101", 899m, 3, trandafiri, olanda, express,
                "Buchetul spectaculos de 101 trandafiri roșii, pentru cererea în căsătorie sau o aniversare de neuitat.",
                "Număr fire: 101\nLungime tulpină: 50 cm\nCuloare: roșu\nGreutate: aprox. 7 kg\nComandă cu: minim 1 zi înainte", 25),

            P("Cutie Rotundă Rose Gold", "cutie-roz", 229m, 9, cutii, olanda, express,
                "Trandafiri roz și albi așezați într-o cutie rotundă rose gold, cu burete floral hidratat.",
                "Flori: trandafiri roz și albi\nNumăr fire: 19\nDimensiune cutie: Ø 20 cm\nDurată: 7–10 zile", 6),
            P("Cutie Neagră cu Trandafiri Roșii", "cutie-neagra", 259m, 7, cutii, sera, express,
                "Cutie neagră elegantă cu capac, plină de trandafiri roșii. Un cadou care impresionează.",
                "Flori: trandafiri roșii\nNumăr fire: 21\nDimensiune cutie: Ø 22 cm\nCuloare cutie: negru", 10),
            P("Cutie Mini Bucurie", "cutie-mini", 129m, 16, cutii, gradina, curier,
                "O cutie mică plină de culoare: germini, mini-trandafiri și crizanteme.",
                "Flori: germini, mini-trandafiri, crizanteme\nDimensiune cutie: 15 × 15 cm\nCulori: mix vesel", 14),

            P("Orhidee Phalaenopsis Albă", "orhidee-alba", 149m, 11, ghiveci, olanda, curier,
                "Orhidee albă cu două tije florale, în ghiveci ceramic. Înflorește de mai multe ori pe an.",
                "Plantă: Phalaenopsis\nNumăr tije: 2\nÎnălțime: 55 cm\nGhiveci: ceramică albă Ø 12 cm\nUdare: o dată pe săptămână", 7),
            P("Orhidee Phalaenopsis Mov", "orhidee-mov", 159m, 8, ghiveci, olanda, curier,
                "Orhidee mov intens, ușor de îngrijit, ideală pentru birou sau sufragerie.",
                "Plantă: Phalaenopsis\nNumăr tije: 2\nÎnălțime: 55 cm\nGhiveci: ceramică gri Ø 12 cm", 11),
            P("Lămâiță în Ghiveci", "lamaita", 89m, 22, ghiveci, sera, ridicare,
                "Lămâiță parfumată (Aloysia) în ghiveci de lut, perfectă pentru balcon sau terasă.",
                "Plantă: lămâiță\nÎnălțime: 35 cm\nGhiveci: lut Ø 14 cm\nLumină: soare direct", 18),
            P("Set Suculente Trio", "suculente", 79m, 25, ghiveci, gradina, curier,
                "Trei suculente diferite în ghivece mici de beton. Aproape imposibil de omorât!",
                "Plante: echeveria, haworthia, crassula\nGhivece: beton Ø 8 cm\nUdare: o dată la 2 săptămâni", 22),

            P("Coș Dulce Surpriză", "cos-dulce", 219m, 8, cosuri, gradina, express,
                "Coș din răchită cu flori de sezon, o cutie de praline și un ursuleț de pluș.",
                "Conține: flori de sezon, praline 150 g, ursuleț 20 cm\nCoș: răchită naturală\nDimensiune: 35 × 25 cm", 3),
            P("Coș Mulțumesc", "cos-multumesc", 179m, 10, cosuri, sera, curier,
                "Coș cu germini colorate, verdeață și un card personalizat cu mesajul tău.",
                "Conține: germini, verdeață, card personalizat\nCoș: răchită albă\nDimensiune: 30 × 20 cm", 16)
        );

        db.DiscountCodes.AddRange(
            new DiscountCode { Code = "PETALA10", Description = "10% reducere la orice comandă", Percent = 10, MinOrderValue = 0m },
            new DiscountCode { Code = "FLORI20", Description = "20% reducere la comenzi peste 300 lei", Percent = 20, MinOrderValue = 300m }
        );

        await db.SaveChangesAsync();
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
    }
}
