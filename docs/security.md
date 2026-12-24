# Notix – cerințele de securitate

Pentru fiecare cerință din barem: cum funcționează, unde e în cod și cum o arăți la prezentare. Căile pornesc din rădăcina repository-ului.

## 1. CSRF

- **Cum funcționează:** după login, serverul pune două cookie-uri: cookie-ul de autentificare (`HttpOnly`, `SameSite=Strict`) și `XSRF-TOKEN`, pe care JavaScript-ul îl poate citi. Orice POST, PUT sau DELETE trebuie să copieze tokenul în antetul `X-XSRF-TOKEN`. O cerere venită de pe alt site nu poate citi cookie-ul, deci nu poate trimite antetul, iar serverul o refuză.
- **Unde e în cod:** `backend/src/Notix.Api/Security/Authentication/AuthenticationServiceCollectionExtensions.cs` (`AddAntiforgery`), `backend/src/Notix.Api/Program.cs` (filtrul global `AutoValidateAntiforgeryTokenAttribute`), `backend/src/Notix.Api/Controllers/AuthController.cs` (`IssueCsrfToken`), `frontend/js/api.js` (trimite antetul).
- **Cum îl arăți:** te loghezi ca cumpărător, deschizi DevTools → Console și rulezi
  `fetch('/api/cart/1', { method: 'POST' }).then(function (r) { console.log(r.status); })`
  Răspunsul e **400**. Aceeași acțiune din butonul „Add to cart” merge, pentru că `api.js` trimite tokenul.

## 2. XSS

- **Cum funcționează:** paginile nu pun niciodată date în pagină ca HTML. Orice valoare trece prin `el()` din `frontend/js/ui.js`, care creează noduri de text și refuză atributele `on...` și linkurile `javascript:`. Politica CSP permite scripturi doar de pe site și de la Google reCAPTCHA, deci chiar și un cod injectat nu ar rula.
- **Unde e în cod:** `frontend/js/ui.js` (`el`, `setSafeAttribute`, `appendChild`), `backend/src/Notix.Api/Security/Headers/SecurityHeadersMiddleware.cs` (CSP), `frontend/.htaccess` (aceeași CSP pe Apache).
- **Cum îl arăți:** îți faci un cont cu numele `<script>alert(1)</script>`, cumperi un material și scrii o recenzie. Numele apare ca text simplu și nu se deschide nicio alertă.

## 3. SQL Injection

- **Cum funcționează:** în cod nu există SQL scris ca text. Toate interogările sunt EF Core LINQ, care trimite valorile ca parametri. La căutare se escapează și `%` și `_` (`LikePattern`).
- **Unde e în cod:** `backend/src/Notix.Api/Repositories/Implementations/MaterialRepository.cs`, `backend/src/Notix.Api/Repositories/Common/LikePattern.cs`. Test: `CatalogSearch_TreatsSqlAsPlainText` în `backend/tests/Notix.Tests/CatalogSearchTests.cs`.
- **Cum îl arăți:** cauți în catalog `' OR 1=1 --`: 0 rezultate, iar catalogul merge în continuare. Rulezi testul.

## 4. Maximum 12 MB pe fișier

- **Cum funcționează:** browserul verifică mărimea înainte de trimitere (`seller-material.js`). Serverul verifică din nou fiecare fișier (`FileValidatorBase.MaxFileSizeBytes`), iar toată cererea de upload e limitată la 80 MB.
- **Unde e în cod:** `backend/src/Notix.Api/Security/FileValidation/FileValidatorBase.cs`, `backend/src/Notix.Api/Controllers/SellerController.cs` (`RequestSizeLimit`), `frontend/js/pages/seller-material.js` (`validateFile`). Test: `FileValidator_RejectsFileLargerThan12MB`.
- **Cum îl arăți:** alegi un PDF de 13 MB în „Publish a material”: formularul spune că e mai mare de 12 MB. Pentru verificarea de pe server rulezi testul.

## 5. Doar extensii aprobate

- **Cum funcționează:** PDF pentru material, JPG/PNG pentru imagini. Serverul verifică atât extensia, cât și primii octeți ai fișierului (semnătura), deci un `.exe` redenumit e refuzat.
- **Unde e în cod:** `backend/src/Notix.Api/Security/FileValidation/FileValidatorBase.cs` (`SignaturesByExtension`, `StartsWith`), `PdfFileValidator.cs`, `ImageFileValidator.cs`. Teste: `FileValidator_RejectsDisallowedExtensions`, `PdfValidator_RejectsFileWithoutPdfSignature`.
- **Cum îl arăți:** redenumești orice `.exe` în `notes.pdf` și îl urci: „The content of notes.pdf does not match its extension.” Încercarea apare în jurnal ca `FileRejected`.

## 6. Rate limiting (100 de cereri pe minut)

- **Cum funcționează:** fiecare adresă IP poate face cel mult 100 de cereri pe minut către `/api/`. Cererea 101 primește **429** și un mesaj JSON. În spatele lui Apache, IP-ul real vine din antetul `X-Forwarded-For`.
- **Unde e în cod:** `backend/src/Notix.Api/Security/RateLimiting/RateLimitingServiceCollectionExtensions.cs`, `backend/src/Notix.Api/Program.cs` (`UseForwardedHeaders`, `UseRateLimiter`).
- **Cum îl arăți:** într-un Command Prompt rulezi
  `for /L %i in (1,1,105) do @curl -s -o NUL -w "%{http_code} " http://localhost:5000/api/stats`
  Ultimele răspunsuri sunt **429**.

## 7. CAPTCHA

- **Cum funcționează:** formularele de login și cont nou afișează Google reCAPTCHA. Serverul trimite tokenul la Google (`siteverify`) cu cheia secretă și refuză cererea dacă Google nu o confirmă.
- **Unde e în cod:** `backend/src/Notix.Api/Security/Captcha/RecaptchaVerifier.cs`, `backend/src/Notix.Api/Services/Implementations/AuthService.cs` (`EnsureCaptchaAsync`), `frontend/js/captcha.js`.
- **Cum îl arăți:** apeși „Log in” fără să bifezi căsuța: „Please confirm you are not a robot.”

## 8. Anti-steganografie

- **Cum funcționează:** imaginile nu se salvează niciodată așa cum au fost urcate. `ImageFileValidator` le decodează și le desenează din nou ca JPEG nou, așa că datele EXIF (GPS, cameră) și orice era ascuns în fișier dispar. PDF-urile cu peste 1 KB de date după marcajul de final `%%EOF`, sau cu scripturi, atașamente ori acțiuni automate, sunt refuzate.
- **Unde e în cod:** `backend/src/Notix.Api/Security/FileValidation/ImageFileValidator.cs` (`RedrawAsJpeg`), `backend/src/Notix.Api/Security/FileValidation/PdfFileValidator.cs`. Teste: `ImageValidator_StripsExifAndOutputsJpeg`, `PdfValidator_RejectsDataAfterEof`, `PdfValidator_RejectsPdfContainingJavaScript`.
- **Cum o arăți:** urci drept copertă o poză de pe telefon care are locația salvată, apoi descarci coperta salvată și te uiți la proprietăți: nu mai are date GPS. Rulezi testele.

## 9. Antete de securitate (nota A)

- **Cum funcționează:** fiecare răspuns are Content-Security-Policy, X-Content-Type-Options, X-Frame-Options, Referrer-Policy și Permissions-Policy, plus Strict-Transport-Security pe HTTPS. Antetul `Server` al API-ului e scos.
- **Unde e în cod:** `backend/src/Notix.Api/Security/Headers/SecurityHeadersMiddleware.cs` (răspunsurile API-ului), `frontend/.htaccess` (paginile servite de Apache), `backend/src/Notix.Api/Program.cs` (`AddServerHeader = false`).
- **Cum le arăți:** verifici site-ul online pe https://securityheaders.com, sau DevTools → Network → orice cerere → Headers.

## 10. .htaccess

- **Cum funcționează:** `frontend/.htaccess` oprește listarea folderelor, blochează fișierele ascunse (`.git`, `.env`, `.htaccess`) și fișierele sursă, de backup sau de baze de date, setează antetele de securitate și cache-ul, afișează paginile proprii 403 și 404 și redirecționează HTTP către HTTPS pe domeniul real. `frontend/internal/.htaccess` protejează paginile interne cu utilizator și parolă (Basic Auth). Fișierul cu parole stă în afara folderului site-ului.
- **Unde e în cod:** `frontend/.htaccess`, `frontend/internal/.htaccess`, `deploy/xampp/notix-local.conf` (Apache local).
- **Cum îl arăți (prin Apache, de exemplu http://localhost/ cu XAMPP):**
  - `/internal/` cere utilizator și parolă;
  - `/.git/config`, `/.env` și `/sitemap.xml.bak` răspund cu **403**;
  - `/css/` (folder fără index) răspunde cu **403** și pagina proprie, nu cu lista de fișiere;
  - `/missing.html` afișează pagina proprie 404.

## În plus

- **Autentificare:** cookie de login `HttpOnly`, `SameSite=Strict`, `Secure` în producție; parolele se păstrează ca hash ASP.NET Core Identity (`PasswordHasher`). Utilizatorii blocați nu se pot loga (test `AuthService_RejectsBlockedUser`).
- **Autorizare pe roluri:** politicile `AnyUser`, `BuyerOrSeller`, `SellerOnly`, `AdminOnly` din `backend/src/Notix.Api/Security/Authorization/Policies.cs`, folosite pe fiecare controller.
- **Jurnal de activitate:** login-urile, upload-urile, fișierele respinse, moderarea, comenzile și descărcările se scriu în `logs/activity-YYYYMMDD.log` și se pot citi și descărca din Admin panel → Activity log.
- **Secrete:** niciodată în Git. Local în User Secrets, pe server în `/etc/notix/notix.env` (permisiuni 600).
