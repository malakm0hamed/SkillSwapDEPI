# SkillSwap

SkillSwap is a .NET 10 skill-exchange app. The solution separates the ASP.NET Core JSON API from a static HTML/CSS/JavaScript frontend; matching and account data are stored with EF Core and SQL Server.

## Requirements

- .NET 10 SDK
- SQL Server LocalDB for development database migrations and demo-user seeding
- Python 3 (or another static HTTP server) to serve the frontend

## Build and test

Run these commands from the solution root:

```powershell
dotnet restore
dotnet build SkillSwap.slnx
dotnet test SkillSwap.slnx
```

The matching test project contains 12 xUnit test cases and uses EF Core InMemory; tests do not require LocalDB.

## Run the API and frontend together

From the solution root, run the one-click startup script:

```powershell
.\run-all.ps1
```

It starts the API at `http://localhost:5138`, serves the frontend on port `5500` bound to all IPv4 interfaces and `::1` for Windows localhost resolution, waits for both services, and opens the development login page. You can open the frontend through either `http://localhost:5500` or `http://127.0.0.1:5500`. In Development, the API applies migrations and seeds demo data at startup. The connection string is configured in `SkillSwap.API\appsettings.json`; update it for your SQL Server installation if needed.

To start the services manually instead, run these commands in separate terminals:
```powershell
dotnet run --project .\SkillSwap.API\SkillSwap.API.csproj --launch-profile http
```
```powershell
python -m http.server 5500 --bind 0.0.0.0 --directory .\SkillSwap.Frontend
```
For `localhost` on Windows, also run this frontend command:
```powershell
python -m http.server 5500 --bind ::1 --directory .\SkillSwap.Frontend
```
The one-click script starts both frontend listeners automatically.

Open `http://localhost:5500/index.html`. The frontend uses the centralized API helper with `credentials: "include"` and automatically fetches and attaches the antiforgery token for state-changing requests. Development CORS allows HTTP/HTTPS origins on `localhost` and `127.0.0.1` at any port. When the frontend is opened on `127.0.0.1`, requests use that same host for the API so browser cookies remain same-site.

The API OpenAPI document is available at `http://localhost:5138/openapi/v1.json`. Development startup applies pending database migrations before seeding demo data.

## Frontend pages

- `index.html` — SkillSwap landing page
- `login.html` — Identity cookie login
- `dev-login.html` — Development-only quick login for seeded accounts
- `my-skills.html` — Offers, learning goals, profile completion, and add/remove modal
- `browse.html` — Search, category/skill/level/verified/mutual filters, cards, and pagination
- `matches.html` — Ranked match cards with “Why this score?” breakdowns
- `session-request.html`, `privacy.html`, and `error.html` — static equivalents of the previous Razor pages

Bootstrap files, the favicon, and the original site/design-system stylesheets and scripts are retained under `SkillSwap.Frontend`. Shared page behavior and API calls are in `SkillSwap.Frontend\js\app.js`.

## API routes

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/health` | Health check |
| `GET` | `/api/auth/csrf` | Issue an anti-forgery request token |
| `POST` | `/api/auth/login` | Sign in with email and password |
| `GET` | `/api/auth/me` | Current account |
| `POST` | `/api/auth/logout` | Sign out |
| `GET`, `POST` | `/api/dev/users`, `/api/dev/login` | Development-only demo login |
| `GET` | `/api/skills/catalog` | Skill catalog |
| `GET` | `/api/skills/mine` | Current user's skills |
| `PUT`, `DELETE` | `/api/skills/mine/{skillId}/{direction}` | Add/update or remove a skill |
| `GET` | `/api/skills/browse` | Filtered and paged mentor search |
| `GET` | `/api/matches` | Recommendations and score breakdowns |
| `POST` | `/api/sessions/requests` | Session booking placeholder (501 until implemented) |

Protected routes use ASP.NET Core Identity cookies. The API enables credentialed CORS for loopback frontend origins. State-changing requests require the anti-forgery cookie and `X-XSRF-TOKEN` header; the centralized frontend helper obtains and sends this token automatically. Enums are serialized as strings and API errors use Problem Details.

## Demo accounts

Development seeding creates ten demo users with varied offers, learning needs, trust scores, and availability. All use password `Test@12345`; use the Quick Login link or `dev-login.html`.

## Matching score

Recommendations are ranked using:

```text
Score = 50 × SkillFit + 20 × LevelFit + 15 × TrustFactor + 15 × Availability
```

- Skill fit is `0.85` for a one-way match and `1.0` for a mutual match; users without an overlapping offer/need are excluded.
- Level fit rewards appropriate mentor levels and discounts over- or under-qualification.
- Trust is neutral (`0.5`) for mentors with fewer than three completed sessions; otherwise it combines trust score and completed-session count.
- Availability is the fraction of learner time slots that overlap; an empty schedule uses a neutral `0.5`.
- At most 12 recommendations are returned, ordered by score and then trust score; self-matches are excluded.

## Project layout

```text
SkillSwap.API/              ASP.NET Core API, Identity, EF Core, migrations, matching services
SkillSwap.Frontend/         Static HTML pages, CSS, JavaScript, and browser assets
SkillSwap.Matching.Tests/   xUnit tests for matching behavior
SkillSwap.slnx              Solution
```
