# UniLab — Resource Management

Aplicație web pentru gestionarea și rezervarea resurselor universitare (săli/laboratoare și echipamente), cu flux de aprobare pentru profesori, panou de administrare și autentificare bazată pe JWT.

## Tehnologii folosite

- **Backend (`saxafon`)**: ASP.NET Core Web API (`.NET 10`), Entity Framework Core + MySQL (`MySql.EntityFrameworkCore`), JWT Bearer Authentication, OpenAPI
- **Frontend (`IPFront`)**: Blazor WebAssembly (`.NET 10`), Bootstrap, teme Light / Dark / System
- **Shared (`Shared`)**: Bibliotecă de clase (`.NET 10`) cu DTO-uri și enum-uri partajate între client și server

## Structura proiectului

```text
.
├── saxafon.sln           # Soluția .NET care include toate cele 3 proiecte
├── saxafon/              # Backend ASP.NET Core Web API + migrări EF Core
├── IPFront/              # Frontend Blazor WebAssembly (UniLab UI)
├── Shared/               # DTO-uri și enum-uri comune (Role, Status, ReservationStatus, Theme)
└── wrangler.jsonc        # Configurație de deploy pentru frontend pe Cloudflare Workers
```

## Funcționalități și roluri

- **`USER`** (rol implicit la înregistrare): vizualizarea catalogului de resurse, verificarea disponibilității săptămânale, crearea și anularea propriilor rezervări, editarea profilului și a setărilor de cont/temă.
- **`PROFESSOR`**: toate funcționalitățile unui `USER`, plus pagina **Approval Requests** (`/professor/approvals`) pentru aprobarea sau respingerea cererilor de rezervare.
- **`ADMIN`**: acces complet, plus **Admin Panel** (`/admin`) pentru adăugarea de săli și echipamente, activarea/dezactivarea resurselor, gestionarea rolurilor utilizatorilor și vizualizarea tuturor rezervărilor.

---

## Cerințe preliminare

Înainte de a porni proiectul local, asigură-te că ai instalate:

1. **[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)**
2. **MySQL Server** (de exemplu MySQL 8.x, XAMPP, Laragon sau Docker)
3. **EF Core CLI** (pentru aplicarea migrărilor):
   ```bash
   dotnet tool install --global dotnet-ef
   ```
4. Un IDE la alegere: **Visual Studio 2022 (v17.14+)**, **JetBrains Rider** sau **VS Code** (sau pur și simplu terminalul).

---

## Configurare (prima pornire)

### 1. Clonează repository-ul

```bash
git clone <URL-UL-REPOSITORY-ULUI>
cd AplicatieIP
```

### 2. Configurează conexiunea la baza de date MySQL

Backend-ul citește cheia `ConnectionStrings:DefaultConnection` folosind providerul MySQL. Aceasta **nu** este salvată în `appsettings.json` din motive de securitate, așa că trebuie configurată local înainte de pornire.

Alege **una** dintre variantele de mai jos:

**Varianta A — .NET User Secrets (recomandat):**
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=unilab;User=root;Password=PAROLA_TA;" --project saxafon
```

**Varianta B — în `saxafon/appsettings.Development.json`:**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=unilab;User=root;Password=PAROLA_TA;"
  },
  "ClientAdressURL": "https://localhost:5007"
}
```

> **Notă:** Pentru un mediu de producție, schimbă și cheia `Jwt:Key` din `saxafon/appsettings.json` folosind User Secrets sau variabile de mediu.

### 3. Aplică migrările bazei de date

Asigură-te că serverul MySQL rulează, apoi creează schema bazei de date rulând:

```bash
dotnet ef database update --project saxafon
```

### 4. Configurează certificatul HTTPS local (dacă este prima dată cu .NET)

```bash
dotnet dev-certs https --trust
```

---

## Cum se deschide și se pornește proiectul

> **Important:** Backend-ul (`saxafon`) și Frontend-ul (`IPFront`) trebuie să ruleze **simultan**, ambele pe profilul **`https`**:
> - **Backend API (`saxafon`)**: `https://localhost:7196`
> - **Frontend Blazor (`IPFront`)**: `https://localhost:5007`

### Varianta 1 — Din Visual Studio

1. Deschide fișierul **`saxafon.sln`** în Visual Studio.
2. În **Solution Explorer**, fă click dreapta pe soluția `saxafon` → **Configure Startup Projects...** (sau **Properties** → **Multiple startup projects**).
3. Selectează **Multiple startup projects** și setează **Action = Start** atât pentru **`saxafon`**, cât și pentru **`IPFront`**.
4. Asigură-te că profilul selectat pentru ambele proiecte este **`https`**.
5. Apasă **F5** (sau butonul **Start**). Browser-ul va deschide automat aplicația la `https://localhost:5007`.

### Varianta 2 — Din Terminal (CLI)

Deschide **două terminale** în folderul rădăcină al proiectului:

**Terminal 1 — pornește Backend-ul (`saxafon`):**
```bash
dotnet run --project saxafon --launch-profile https
```

**Terminal 2 — pornește Frontend-ul (`IPFront`):**
```bash
dotnet run --project IPFront --launch-profile https
```

După pornirea ambelor proiecte, accesează aplicația în browser la:
**`https://localhost:5007`**

---

## Crearea primului cont de Administrator

Conturile noi create din pagina `/register` primesc implicit rolul `USER`. Pentru a promova primul utilizator la `ADMIN`:

1. Înregistrează un cont din interfața aplicației (`/register`).
2. Rulează următoarea interogare în baza de date MySQL:
   ```sql
   UPDATE Users SET role = 'ADMIN' WHERE email = 'emailul_tau@exemplu.ro';
   ```
3. Fă **Logout** și autentifică-te din nou (rolul este reîncărcat în tokenul JWT la login).

Ulterior, din **Admin Panel** (`/admin`), administratorul poate crea săli/echipamente și poate schimba rolurile celorlalți utilizatori (`USER`, `PROFESSOR`, `ADMIN`).

---

## Probleme frecvente (Troubleshooting)

- **`InvalidOperationException: Nu sa gasit ConnectionString`**
  Nu a fost configurată cheia `ConnectionStrings:DefaultConnection` (vezi pasul 2 de configurare).
- **Erori CORS în consola browser-ului**
  Verifică să ai pornit `IPFront` pe **`https://localhost:5007`** (profilul `https`, nu `http`). Originea permisă de backend este definită în `ClientAdressURL` (`saxafon/appsettings.Development.json`).
- **Eroare SSL / certificat neacceptat în browser**
  Rulează `dotnet dev-certs https --trust` și repornește browser-ul.
- **Frontend-ul nu se conectează la API**
  Verifică dacă backend-ul rulează pe `https://localhost:7196` și corespunde cu `WebApiURL` din `IPFront/wwwroot/appsettings.json`.

---

## Deploy (opțional — Cloudflare Workers)

Frontend-ul Blazor WebAssembly include configurație pentru deploy pe Cloudflare Workers (`wrangler.jsonc`):

```bash
dotnet publish IPFront/IPFront.csproj -c Release -o publish
npx wrangler deploy
```

Pentru mediul de producție, actualizează:
- `IPFront/wwwroot/appsettings.Production.json` → `WebApiURL` (adresa publică a API-ului)
- `saxafon/appsettings.Production.json` → `ClientAdressURL` (adresa publică a frontend-ului)