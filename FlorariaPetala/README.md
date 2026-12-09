# Florăria Petală

Proiect la Comerț Electronic, **Tema II: aplicație web MVC personalizată (individual)**.
Este un magazin online de flori făcut în **ASP.NET Core MVC (.NET 9)**, cu Entity Framework Core, PostgreSQL, ASP.NET Identity și Bootstrap 5.

## Pornire

Cerință: PostgreSQL pornit pe `localhost:5432`. Datele de conectare sunt în `appsettings.json`:

```
Host=localhost;Port=5432;Database=florariapetala;Username=postgres;Password=1234
```

```bash
cd FlorariaPetala
dotnet run
```

Apoi deschide adresa afișată în terminal (de ex. `http://localhost:5xxx`).

La prima pornire, aplicația creează automat baza de date `florariapetala` în PostgreSQL, cu rolurile, conturile demo, 5 categorii, 3 furnizori, 3 modalități de livrare și 20 de produse.
Baza se vede în **pgAdmin**: Servers → PostgreSQL 18 → Databases → `florariapetala` → Schemas → public → Tables.
Tabelele și coloanele au nume în română (`Produse`, `Categorii`, `Comenzi`, `Pret`, `Stoc`...). Codul C# rămâne în engleză, iar maparea numelor e făcută în `Data/ApplicationDbContext.cs`.

Pentru a reveni la datele inițiale: oprește aplicația, în pgAdmin dă click dreapta pe `florariapetala` → Delete, apoi pornește aplicația din nou.

## Conturi demo

| Rol    | Email              | Parolă       |
|--------|--------------------|--------------|
| Admin  | `admin@petala.ro`  | `Admin123!`  |
| Client | `client@petala.ro` | `Client123!` |

Conturile create din pagina „Creează cont” primesc automat rolul **Client**.

## Funcționalități

### Raportarea I ✅
- **Autentificare** cu 2 roluri (Admin și Client): înregistrare, login, logout, pagină „Acces interzis”.
- **Produse (CRUD, doar admin)**: adăugare, editare, ștergere, cu încărcare de imagine.
  Fiecare produs are nume, descriere, specificații, preț, stoc, furnizor, modalitate de livrare și categorie.
- **Administrare** pentru categorii, furnizori și modalități de livrare (nu se poate șterge una folosită de produse).
- **Răsfoire**: pagina principală, catalog cu filtrare pe categorii, sortare (preț, nume, noutate), paginare, pagina de detalii a produsului și pagina de categorii.
- **Căutare** după nume, descriere sau categorie.

### Raportarea II ✅
- **Wishlist / favorite**: inimioară pe fiecare produs (adaugă/scoate), pagina „Favorite”, mutare din favorite în coș și invers.
- **Coș de cumpărături**: adăugare cu cantitate, modificare cantitate (+/−), ștergere, verificare stoc.
  Sumarul comenzii include costul livrării, iar livrarea la domiciliu e gratuită pentru comenzi de peste 500 lei (calculat pe valoarea produselor, fără reducerea din cod).
- **Flow de cumpărare (checkout)**:
  - date de livrare (destinatar, telefon, adresă, oraș, dată dorită, mesaj pe card) și alegerea modalității de livrare
  - plată cu cardul simulată: număr validat cu algoritmul Luhn, dată de expirare, CVV; se salvează doar ultimele 4 cifre
  - **cod de reducere** cu condiții: `PETALA10` (−10% la orice comandă), `FLORI20` (−20% la comenzi de minim 300 lei)
  - la plasare: se creează comanda, scade stocul și se golește coșul, totul într-o singură tranzacție
- **Istoric comenzi**: lista comenzilor clientului, detalii cu status (Plasată → În pregătire → Expediată → Livrată), „Comandă din nou”, anulare cât timp comanda e doar plasată (stocul se returnează).
- **Admin, comenzi**: toate comenzile, filtrare după status, schimbarea statusului.

### Produse fără stoc
- Pe site, produsele cu stoc 0 apar „Stoc epuizat”: imagine gri, nu pot fi puse în coș, apar la finalul catalogului.
  Pe pagina produsului apare „Momentan nu mai avem acest produs”, cu un mesaj scris de admin (ex. „Revine în stoc pe 20 noiembrie”).
- Adminul vede în meniu câte produse sunt fără stoc și o alertă pe pagina de produse. Poate filtra „Fără stoc” / „Stoc mic”
  și poate **modifica stocul direct din tabel**. Când stocul crește din nou, produsul redevine disponibil automat.

Card de test: `4242 4242 4242 4242`, orice dată viitoare (ex. `12/30`), orice CVV.

## Structura proiectului (MVC)

```
Controllers/   AccountController, HomeController, ProductsController,
               CategoriesController, SuppliersController, DeliveryMethodsController,
               WishlistController, CartController (coș + checkout), OrdersController
Models/        Product, Category, Supplier, DeliveryMethod, ApplicationUser,
               WishlistItem, CartItem, Order, OrderItem, DiscountCode (ShopEntities.cs)
ViewModels/    modele pentru formulare (login, register, produs, catalog, coș, checkout)
Views/         paginile Razor (.cshtml)
Data/          ApplicationDbContext (EF Core) și SeedData (date inițiale)
Services/      ShopService (totaluri, reduceri, livrare), salvarea imaginilor,
               formatarea prețurilor, mesaje Identity în română
wwwroot/       CSS, JS, imagini produse, imagini încărcate (uploads/)
```
