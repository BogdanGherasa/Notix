# Notix – structura OOP

Documentul arată unde se află în cod cerințele OOP din barem. Toate căile pornesc din rădăcina repository-ului.

## Arhitectura: MVC + Repository

| Strat | Ce face | Unde |
|---|---|---|
| **Controllers** (C din MVC) | Primesc cererea HTTP, verifică rolul, cheamă un serviciu, întorc JSON | `backend/src/Notix.Api/Controllers/` (13 controllere) |
| **Models** (M din MVC) | Entitățile salvate în baza de date și DTO-urile trimise browserului | `backend/src/Notix.Api/Models/Entities/`, `backend/src/Notix.Api/Models/Dtos/` |
| **Views** (V din MVC) | Paginile HTML, completate cu date de JavaScript | `frontend/*.html`, `frontend/js/` |
| **Services** | Regulile aplicației: prețuri, permisiuni, plăți, moderare | `backend/src/Notix.Api/Services/Implementations/` |
| **Repositories** | Singurul cod care vorbește cu baza de date (EF Core LINQ, fără SQL scris de mână) | `backend/src/Notix.Api/Repositories/Implementations/` |

O cerere trece prin **Controller → Service → Repository → baza de date**. Fiecare strat depinde de interfața stratului următor, nu de clasă.

## Clasele principale

| Clasă | Rol | Fișier |
|---|---|---|
| `MaterialsController` | Catalogul public, detaliile materialului, recenzii, descărcare | `backend/src/Notix.Api/Controllers/MaterialsController.cs` |
| `SellerController` | Vânzătorul își creează, editează și șterge materialele | `backend/src/Notix.Api/Controllers/SellerController.cs` |
| `CheckoutController` | Pornește plata Stripe și o confirmă | `backend/src/Notix.Api/Controllers/CheckoutController.cs` |
| `MaterialService` | Validează un material, verifică fișierele, le salvează | `backend/src/Notix.Api/Services/Implementations/MaterialService.cs` |
| `OrderService` | Creează comanda, o marchează plătită (idempotent) | `backend/src/Notix.Api/Services/Implementations/OrderService.cs` |
| `StripePaymentService` | Singura clasă care știe de Stripe | `backend/src/Notix.Api/Services/Implementations/StripePaymentService.cs` |
| `Repository<T>` | Acces generic la date: citire, adăugare, ștergere, salvare | `backend/src/Notix.Api/Repositories/Implementations/Repository.cs` |
| `MaterialRepository` | Căutarea din catalog, filtre, materiale recomandate și asemănătoare | `backend/src/Notix.Api/Repositories/Implementations/MaterialRepository.cs` |
| `PdfFileValidator` | Verifică PDF-urile: semnătură, scripturi, date ascunse, pagini | `backend/src/Notix.Api/Security/FileValidation/PdfFileValidator.cs` |
| `ImageFileValidator` | Verifică imaginile și le redesenează ca JPEG curat | `backend/src/Notix.Api/Security/FileValidation/ImageFileValidator.cs` |
| `SecurityHeadersMiddleware` | Adaugă CSP și celelalte antete de securitate | `backend/src/Notix.Api/Security/Headers/SecurityHeadersMiddleware.cs` |
| `ExceptionHandlingMiddleware` | Transformă orice excepție într-o eroare JSON cu codul de stare potrivit | `backend/src/Notix.Api/Exceptions/Middleware/ExceptionHandlingMiddleware.cs` |
| `SerilogActivityLogger` | Scrie jurnalul de activitate în fișier | `backend/src/Notix.Api/Logging/SerilogActivityLogger.cs` |
| `NotixDbContext` | Contextul EF Core pentru baza de date | `backend/src/Notix.Api/Data/NotixDbContext.cs` |

## Interfețe

| Interfață | Implementată de | Fișier |
|---|---|---|
| `IRepository<T>` | `Repository<T>` | `backend/src/Notix.Api/Repositories/Interfaces/IRepository.cs` |
| `IMaterialRepository`, `IOrderRepository`, `ICartRepository`, `IReviewRepository`, `IUserRepository` (toate extind `IRepository<T>`) | `MaterialRepository`, `OrderRepository`, `CartRepository`, `ReviewRepository`, `UserRepository` | `backend/src/Notix.Api/Repositories/Interfaces/` |
| `ILookupRepository` | `LookupRepository` | `backend/src/Notix.Api/Repositories/Interfaces/ILookupRepository.cs` |
| `IFileValidator` | `FileValidatorBase` → `PdfFileValidator`, `ImageFileValidator` | `backend/src/Notix.Api/Security/FileValidation/IFileValidator.cs` |
| `IFileStorage` | `LocalFileStorage` | `backend/src/Notix.Api/Storage/IFileStorage.cs` |
| `IPaymentService` | `StripePaymentService` | `backend/src/Notix.Api/Services/Interfaces/IPaymentService.cs` |
| `ICaptchaVerifier` | `RecaptchaVerifier` | `backend/src/Notix.Api/Security/Captcha/ICaptchaVerifier.cs` |
| `IActivityLogger` | `SerilogActivityLogger` | `backend/src/Notix.Api/Logging/IActivityLogger.cs` |
| `IActivityLogReader` | `ActivityLogReader` | `backend/src/Notix.Api/Logging/IActivityLogReader.cs` |
| `IAuthService`, `ICatalogService`, `IMaterialService`, `ICartService`, `IOrderService`, `ILibraryService`, `IReviewService`, `ILookupService`, `IAdminMaterialService`, `IAdminUserService`, `IAdminCatalogService` | serviciul cu același nume, fără `I` | `backend/src/Notix.Api/Services/Interfaces/` |

Pentru că serviciile cunosc doar interfețe, testele unitare înlocuiesc Stripe, reCAPTCHA, stocarea fișierelor și jurnalul cu clase false simple (`backend/tests/Notix.Tests/Fakes/`).

## Moștenire

1. **Entități** – `BaseEntity` (`Id`, `CreatedAt`) → `User`, `University`, `Faculty`, `Subject`, `Category`, `Material`, `MaterialPreview`, `Tag`, `Order`, `OrderItem`, `Review`, `ContactMessage`.
   Fișier: `backend/src/Notix.Api/Models/Entities/BaseEntity.cs`.
2. **Validatori de fișiere** – clasa abstractă `FileValidatorBase` verifică ce au în comun toate fișierele (fișier gol, limita de 12 MB, extensie permisă, semnătură) și cheamă metoda abstractă `InspectContentAsync`, pe care o implementează fiecare copil:
   `PdfFileValidator` (scripturi, date ascunse, număr de pagini) și `ImageFileValidator` (dimensiuni, redesenare ca JPEG).
   Fișier: `backend/src/Notix.Api/Security/FileValidation/FileValidatorBase.cs`.
3. **Excepții** – clasa abstractă `NotixException` (poartă codul de stare HTTP) → `ValidationException` (400), `NotFoundException` (404), `ForbiddenException` (403), `ConflictException` (409), `FileRejectedException` (400/413/415), `PaymentException` (502).
   Folder: `backend/src/Notix.Api/Exceptions/Common/`.
4. **Repositories** – clasa generică `Repository<T>` → `MaterialRepository`, `OrderRepository`, `CartRepository`, `ReviewRepository`, `UserRepository`.

## Excepții tratate

`ExceptionHandlingMiddleware` (`backend/src/Notix.Api/Exceptions/Middleware/ExceptionHandlingMiddleware.cs`) prinde orice excepție și răspunde cu `{ "error": "...", "details": { ... } }`:

| Excepție | Cod | Când apare |
|---|---|---|
| `ValidationException` | 400 | Date invalide în formular; `details` are câte un mesaj pentru fiecare câmp |
| `FileRejectedException` | 400 / 413 / 415 | Fișier prea mare, de tip greșit sau cu conținut ascuns |
| `ForbiddenException` | 403 | Acțiune nepermisă, de exemplu o recenzie fără cumpărare |
| `NotFoundException` | 404 | Materialul, comanda sau utilizatorul nu există |
| `ConflictException` | 409 | Deja în coș, deja cumpărat, deja recenzat |
| `PaymentException` | 502 | Plățile nu sunt configurate |
| `DbUpdateException` (EF Core) | 409 | O constrângere din baza de date a fost încălcată |
| `StripeException` (Stripe.net) | 502 | Stripe nu a răspuns sau a refuzat cererea |
| orice altă excepție | 500 | Scrisă în log cu tot stack trace-ul; utilizatorul vede un mesaj general |
