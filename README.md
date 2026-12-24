# Notix

[![CI/CD](https://github.com/BogdanGherasa/Notix/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/BogdanGherasa/Notix/actions/workflows/ci-cd.yml)

Notix este un site unde studenții cumpără și vând notițe și materiale de studiu în format PDF: cursuri, seminarii, laboratoare, proiecte și subiecte de examen rezolvate, ordonate după universitate, facultate, materie și an de studiu.

## Tehnologii

- **Backend:** ASP.NET Core Web API (.NET 10), Entity Framework Core, SQLite
- **Frontend:** HTML, CSS și JavaScript simplu (fără framework)
- **Plăți:** Stripe Checkout (modul test)
- **Server web:** Apache (XAMPP local, Ubuntu în producție)

## Structura

- `backend/` — soluția .NET (`Notix.Api` + `Notix.Tests`)
- `frontend/` — paginile HTML, CSS și JS
- `deploy/` — configurații pentru Apache și server
- `docs/` — documentația proiectului: [OOP](docs/oop.md), [securitate](docs/security.md), [API](docs/api.md), [baza de date](docs/database.md)

Planul de implementare se află în [`PLAN.md`](PLAN.md).

## Pornire locală

1. Secretele se pun în User Secrets, din folderul `backend/src/Notix.Api`:
   ```
   dotnet user-secrets set "Admin:Email" "admin@admin.ro"
   dotnet user-secrets set "Admin:Password" "parola-ta"
   dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
   ```
2. Pornește API-ul din Visual Studio (profilul **http**) sau cu `dotnet run --project backend/src/Notix.Api --launch-profile http`.
3. Deschide `http://localhost:5000`. În Development, API-ul servește și folderul `frontend/`.

## Teste

```
dotnet test backend/Notix.sln
```

16 teste unitare (xUnit, SQLite în memorie, clase false pentru Stripe, reCAPTCHA, stocare și jurnal), în `backend/tests/Notix.Tests/`.

## Apache local (XAMPP)

Așa se demonstrează regulile din `.htaccess` (antete, fișiere blocate, pagini 403/404, zona `/internal/` cu parolă).

1. Instalează XAMPP în `C:\xampp`.
2. Deschide `deploy/xampp/notix-local.conf` și verifică `NOTIX_ROOT`: trebuie să fie calea către folderul proiectului, cu `/` și fără `/` la final.
3. Adaugă la finalul fișierului `C:\xampp\apache\conf\httpd.conf` linia:
   ```
   Include "C:/Users/proyi/Desktop/Notix/deploy/xampp/notix-local.conf"
   ```
4. Creează fișierul cu parola pentru `/internal/` (în afara folderului site-ului):
   ```
   mkdir C:\xampp\notix
   C:\xampp\apache\bin\htpasswd.exe -c C:\xampp\notix\.htpasswd admin
   ```
5. Pornește API-ul (pasul 2 de la „Pornire locală”), apoi pornește Apache din XAMPP Control Panel.
6. Deschide `http://localhost/`. Paginile vin de la Apache, iar `/api/` e trimis mai departe către API pe portul 5000.

Dacă Apache nu pornește, portul 80 e ocupat de alt program (de exemplu IIS sau Skype); oprește-l sau schimbă portul în XAMPP.

## CI/CD (GitHub Actions)

Fișierul `.github/workflows/ci-cd.yml`:

- la **orice push** și la pull request-uri către `main`: restore, build, teste, publicarea API-ului pentru Linux;
- la **push pe `main`**: copiază API-ul în `/opt/notix/api/` și frontend-ul în `/var/www/notix/` pe server prin SSH, repornește serviciul `notix` și verifică dacă răspunde.

Pentru deploy, în GitHub → Settings → Secrets and variables → Actions se adaugă secretele `SSH_HOST`, `SSH_USER`, `SSH_PRIVATE_KEY` și variabila `DEPLOY_ENABLED` = `true`. Până la setarea variabilei, job-ul de deploy e sărit (nu apare ca eșuat), iar build-ul și testele rulează la fiecare push.
