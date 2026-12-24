# Notix – API

Toate endpoint-urile sunt sub `/api/`. Răspunsurile sunt JSON. Erorile arată așa: `{ "error": "message", "details": { "field": "message" } }`.
POST, PUT și DELETE au nevoie de antetul `X-XSRF-TOKEN` (vezi `docs/security.md`, secțiunea 1). Prețurile sunt numere întregi înmulțite cu 100 (2499 = 24,99 RON), cu excepția formularelor, unde vânzătorul scrie `24.99` sau `24,99`.

## Autentificare – `AuthController`

| Metodă | Cale | Cine | Ce face |
|---|---|---|---|
| GET | `/api/auth/csrf` | oricine | Pune cookie-ul `XSRF-TOKEN` |
| POST | `/api/auth/register` | oricine | `{ email, password, displayName, role: Buyer|Seller, captchaToken }` → utilizatorul, deja logat |
| POST | `/api/auth/login` | oricine | `{ email, password, captchaToken }` → utilizatorul |
| POST | `/api/auth/logout` | logat | 204 |
| GET | `/api/auth/me` | oricine | Utilizatorul curent, sau 204 pentru vizitator |

## Catalog – `MaterialsController`, `LookupsController`, `ConfigController`

| Metodă | Cale | Cine | Ce face |
|---|---|---|---|
| GET | `/api/materials?search&universityId&facultyId&categoryId&minPrice&maxPrice&sort&page` | oricine | `{ items, total, page, pageSize }`, 12 pe pagină; `sort` = `price_asc`, `price_desc`, `title` sau cele mai noi |
| GET | `/api/materials/featured` | oricine | Până la 6 materiale cu cele mai bune note |
| GET | `/api/materials/{id}` | oricine | Detalii + `viewer` (`isAuthor`, `owned`, `inCart`, `canBuy`, `canReview`) |
| GET | `/api/materials/{id}/similar` | oricine | Până la 4 materiale de la aceeași materie sau categorie |
| GET | `/api/materials/{id}/reviews` | oricine | Recenziile, cele mai noi primele |
| GET | `/api/materials/{id}/cover` | oricine | Coperta (JPEG) |
| GET | `/api/materials/{id}/previews/{n}` | oricine | Previzualizarea n |
| POST | `/api/materials/{id}/reviews` | Buyer, Seller | `{ rating: 1-5, comment }`, doar după cumpărare, o singură dată |
| GET | `/api/materials/{id}/download` | cumpărătorul lui, vânzătorul lui, Admin | PDF-ul |
| GET | `/api/lookups/categories` | oricine | Categoriile |
| GET | `/api/lookups/universities` | oricine | Universitățile cu facultăți și materii |
| GET | `/api/stats` | oricine | `{ materials, universities, sellers, sales }` |
| GET | `/api/config/public` | oricine | `{ recaptchaSiteKey }` |

## Coș, plată, bibliotecă – `CartController`, `CheckoutController`, `LibraryController`, `StripeWebhookController`

| Metodă | Cale | Cine | Ce face |
|---|---|---|---|
| GET | `/api/cart` | Buyer, Seller | `{ items, count, total }` |
| POST | `/api/cart/{materialId}` | Buyer, Seller | Adaugă; 409 dacă e deja în coș sau deja cumpărat |
| DELETE | `/api/cart/{materialId}` | Buyer, Seller | Scoate |
| POST | `/api/checkout` | Buyer, Seller | `{ url }` pentru pagina Stripe; 409 cu `details` dacă unele materiale au fost scoase din coș |
| GET | `/api/checkout/confirm?session_id=` | Buyer, Seller | `{ status: Pending|Paid|Canceled }` |
| POST | `/api/stripe/webhook` | Stripe | Semnat cu `Stripe-Signature`; marchează comanda plătită sau anulată |
| GET | `/api/library` | Buyer, Seller | Materialele cumpărate, cu linkuri de descărcare |

## Vânzător – `SellerController`

| Metodă | Cale | Ce face |
|---|---|---|
| GET | `/api/seller/materials` | Materialele proprii, cu stare, vânzări și încasări |
| GET | `/api/seller/materials/{id}` | Un material propriu, pentru formularul de editare |
| POST | `/api/seller/materials` | Formular multipart: `title, description, subjectId, categoryId, price, tags, pdf, cover, previews[]` (max 4 previzualizări, 12 MB pe fișier, 80 MB pe cerere) |
| PUT | `/api/seller/materials/{id}` | Același formular; fișierele sunt opționale. Un PDF nou sau editarea unui material respins îl trimite înapoi la verificare |
| DELETE | `/api/seller/materials/{id}` | Ștergere logică: dispare din catalog, cumpărătorii îl păstrează |

## Admin – `AdminMaterialsController`, `AdminUsersController`, `AdminCatalogController`, `AdminLogsController`

| Metodă | Cale | Ce face |
|---|---|---|
| GET | `/api/admin/materials?status=Pending|Approved|Rejected` | Materialele pentru moderare (toate, dacă lipsește starea) |
| POST | `/api/admin/materials/{id}/approve` | Aprobă |
| POST | `/api/admin/materials/{id}/reject` | `{ reason }` (5-500 caractere) |
| PUT | `/api/admin/materials/{id}` | `{ title, description, price, subjectId, categoryId }` |
| DELETE | `/api/admin/materials/{id}` | Ștergere logică |
| GET | `/api/admin/users` | Toți utilizatorii |
| POST | `/api/admin/users/{id}/block`, `/unblock` | Blochează sau deblochează (nu și adminii) |
| GET, POST | `/api/admin/categories` | Listă, adăugare `{ name }` |
| PUT, DELETE | `/api/admin/categories/{id}` | Redenumire, ștergere (409 dacă are materiale) |
| GET, POST | `/api/admin/universities` | Listă, adăugare `{ name, city }` |
| PUT, DELETE | `/api/admin/universities/{id}` | Editare, ștergere (409 dacă are facultăți) |
| GET, POST | `/api/admin/faculties` | Listă, adăugare `{ universityId, name }` |
| PUT, DELETE | `/api/admin/faculties/{id}` | Editare, ștergere (409 dacă are materii) |
| GET, POST | `/api/admin/subjects` | Listă, adăugare `{ facultyId, name, studyYear: 1-6 }` |
| PUT, DELETE | `/api/admin/subjects/{id}` | Editare, ștergere (409 dacă are materiale) |
| GET | `/api/admin/logs?date=YYYY-MM-DD&userId&action` | Intrările dintr-o zi din jurnalul de activitate |
| GET | `/api/admin/logs/download?date=YYYY-MM-DD` | Fișierul de jurnal al acelei zile |
