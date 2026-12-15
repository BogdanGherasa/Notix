# T-06 — Excepții și middleware ✅

## Ce am făcut

Toate fișierele sunt în `backend/src/Notix.Api/Exceptions/`, pe subfoldere:

```
Exceptions/
├─ Common/       NotixException, NotFoundException, ForbiddenException, ValidationException,
│                ConflictException, FileRejectedException, PaymentException
└─ Middleware/   ExceptionHandlingMiddleware, ErrorResponse
```

Codul nu are comentarii, iar toate mesajele sunt în engleză.

- **`NotixException`** (abstractă): moștenește `Exception` și adaugă `StatusCode` (doar citire). Constructorul primește codul HTTP, mesajul și, opțional, excepția originală (`innerException`).
- **Excepțiile derivate**, fiecare cu codul ei fix și un mesaj implicit (unde are sens):
  - `NotFoundException` → 404, „The requested resource was not found.”;
  - `ForbiddenException` → 403, „You do not have permission to perform this action.”;
  - `ValidationException` → 400, „The submitted data is not valid.”, plus `Errors` (dicționar câmp → mesaj, gol dacă nu se dă);
  - `ConflictException` → 409, fără mesaj implicit (un conflict trebuie explicat);
  - `FileRejectedException` → 400, 413 sau 415, dat la creare; orice alt cod aruncă `ArgumentOutOfRangeException`;
  - `PaymentException` → 502, „The payment could not be processed.”, cu `innerException` opțional.
- **`ErrorResponse`**: record-ul răspunsului de eroare, `{ "error": "...", "details": { ... } }`; `details` lipsește când nu există.
- **`ExceptionHandlingMiddleware`**: pune un `try/catch` în jurul întregului pipeline și transformă excepțiile în JSON:
  - `ValidationException` → codul ei, cu `details` din `Errors` (doar dacă nu e gol);
  - orice altă `NotixException` → `StatusCode` și `Message` ale ei;
  - `DbUpdateException` → 409, „The data conflicts with existing information.”;
  - `StripeException` → 502, „The payment could not be processed.”;
  - orice altceva → 500, „An unexpected error occurred.” (detaliile și stack trace-ul doar în log).
  - Log: avertisment pentru 4xx (cu mesajul; pentru `DbUpdateException` și cu excepția), eroare cu excepția completă pentru 5xx. Dacă răspunsul a început deja să fie trimis, scrie eroarea în log și o aruncă mai departe (nu mai poate schimba statusul).
- **`Program.cs`**: `app.UseMiddleware<ExceptionHandlingMiddleware>()` imediat după migrare și seed, înaintea celorlalte middleware-uri (ordinea completă se stabilește în T-13).
- **`PLAN.md`**: T-06 bifat; regula 4 schimbată: tot textul din aplicație este în engleză (decizia utilizatorului).
- Am șters `Exceptions/.gitkeep`.

## Verificare

- `dotnet build`: 0 erori (8 avertismente NU1903 pentru `System.Text.Json`, existente dinainte).
- Am rulat aplicația cu un controller temporar (șters după test) care arunca fiecare tip de excepție. Rezultate, toate cu `Content-Type: application/json; charset=utf-8`:

| Excepție aruncată | Status | Corp |
|---|---|---|
| `NotFoundException("Material not found.")` | 404 | `{"error":"Material not found."}` |
| `NotFoundException()` | 404 | `{"error":"The requested resource was not found."}` |
| `ForbiddenException()` | 403 | `{"error":"You do not have permission to perform this action."}` |
| `ValidationException` cu erori | 400 | `{"error":"Invalid form.","details":{"title":"Title is required."}}` |
| `ValidationException` fără erori | 400 | `{"error":"You cannot buy your own material."}` (fără `details`) |
| `ConflictException` | 409 | `{"error":"The material is already in the cart."}` |
| `FileRejectedException(413, ...)` | 413 | `{"error":"The file exceeds 12 MB."}` |
| `PaymentException` | 502 | `{"error":"The payment could not be processed."}` |
| `DbUpdateException` | 409 | `{"error":"The data conflicts with existing information."}` |
| `StripeException` | 502 | `{"error":"The payment could not be processed."}` |
| `FileRejectedException(500, ...)` | 500 | `{"error":"An unexpected error occurred."}` |
| `InvalidOperationException("secret internal detail")` | 500 | `{"error":"An unexpected error occurred."}`; textul intern apare doar în log |

- În log: `warn` pentru 4xx, `fail` cu tipul excepției și stack trace-ul pentru 5xx.

## Diferențe față de plan

1. **Mesajele sunt în engleză**, nu în română, la cererea utilizatorului (regula 4 din PLAN.md a fost actualizată).
2. **`ErrorResponse`** este un fișier separat, ca formatul să poată fi refolosit (de exemplu de rate limiter, în T-09).
3. **`FileRejectedException` verifică codul** (doar 400, 413, 415), ca o greșeală de programare să fie prinsă imediat.
4. Fișierele sunt în `Exceptions/Common/` și `Exceptions/Middleware/`, după regula de organizare pe subfoldere.

## Întrebări / nerezolvate

Niciuna.
