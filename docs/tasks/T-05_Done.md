# T-05 — Seeder ✅

## Ce am făcut

- **`backend/src/Notix.Api/Data/Seeding/DbSeeder.cs`** (nou): clasa `DbSeeder`, cu metoda publică `SeedAsync()`. Creează **doar contul de admin**, din `Admin:Email` și `Admin:Password`:
  - dacă există deja un utilizator cu rolul Admin, nu face nimic (idempotent);
  - dacă e-mailul sau parola lipsesc din configurație, scrie un avertisment în log și nu creează nimic;
  - dacă e-mailul este deja folosit de un cont care nu e admin, scrie un avertisment și nu creează nimic (altfel inserarea ar pica pe indexul unic);
  - altfel creează utilizatorul cu e-mailul normalizat (`Trim` + litere mici), `DisplayName = "Administrator"`, `Role = Admin` și parola salvată ca hash cu `PasswordHasher<User>` (același hasher pe care îl va folosi login-ul din T-07). `CreatedAt` și `SecurityStamp` se completează automat.
- **`backend/src/Notix.Api/Program.cs`** (modificat):
  - `builder.Services.AddScoped<DbSeeder>();`
  - după `app.LogNotixConfiguration()`, într-un scope creat la pornire: `Database.MigrateAsync()` (aplică migrările), apoi `DbSeeder.SeedAsync()`.
- **`PLAN.md`**: secțiunea 4 „Date inițiale” descrie seed-ul redus (doar adminul); T-05 bifat și reformulat; criteriul „Gata când” de la T-14 nu mai depinde de datele demo; scos `Seed__DemoData=true` din T-46; actualizate comentariile pentru `Data/` și `SeedData/` din structura repo-ului.
- **`docs/OPEN-QUESTIONS.md`**: două întrebări noi (vezi mai jos) și o actualizare la întrebarea despre contul de admin.

Codul nu are comentarii.

## Verificare

- `dotnet build`: 0 erori (8 avertismente NU1903 pentru `System.Text.Json`, existente dinainte).
- Aplicația pornită de trei ori pe o bază de date temporară (`ConnectionStrings__Default` suprascris, `notix.db` neatins):
  1. fără `Admin:Email` / `Admin:Password` → migrarea `InitialCreate` aplicată, apare avertismentul „Admin:Email or Admin:Password is not set”, niciun utilizator creat;
  2. cu `Admin:Email = " Admin@Notix.TEST "` și o parolă → „Admin account admin@notix.test created.”;
  3. a treia pornire → niciun mesaj, nimic inserat.
- În baza de date: un singur rând în `Users` (`admin@notix.test`, `Role = 3`, `IsBlocked = 0`, `SecurityStamp` de 36 de caractere, `PasswordHash` în formatul `PasswordHasher` v3, `CreatedAt` completat) și o singură migrare în `__EFMigrationsHistory`.

## Diferențe față de plan

1. **Seed redus la contul de admin**, la cererea utilizatorului. Nu se mai creează categorii, universități, facultăți, materii, utilizatori demo, materiale, recenzii sau comenzi, iar fișierele demo din `SeedData/` nu au mai fost generate. PLAN.md este actualizat.
2. **`DbSeeder` este în `Data/Seeding/`** (namespace `Notix.Api.Data.Seeding`), nu direct în `Data/`, după regula de organizare pe subfoldere.
3. **Verificare în plus**: un e-mail de admin deja folosit de un cont obișnuit nu oprește pornirea aplicației, ci produce un avertisment.

## Întrebări / nerezolvate

1. **`Seed:DemoData` nu mai este folosit**: trebuie decis dacă setarea se șterge (din `appsettings*.json`, `SeedOptions`, `deploy/.env.example`) sau rămâne.
2. **Catalog gol pe o bază nouă**: până la panoul admin (T-25), categoriile și universitățile trebuie introduse manual pentru a testa T-14…T-18.
3. **Contul de admin local** se creează abia după setarea `Admin:Email` și `Admin:Password` în User Secrets.
