# ImmiRank

SkillSelect EOI calculator and pool visualizer for Australian skilled migration visas (189 / 190 / 491).

Enter your profile, get your EOI score live, and see where you rank in the current SkillSelect pool.

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)

---

## Starting the project

You need three terminals.

### Terminal 1 — Infrastructure

```bash
cd /Users/book/Projects/immi-rank
docker compose up -d
```

Wait ~15 seconds for Elasticsearch to finish initialising, then verify:

```bash
curl -s http://localhost:9200/_cluster/health | grep status
# Expected: "status":"green" or "status":"yellow"
```

### Terminal 2 — Backend API

Apply the database migration (first time only).

The compose setup creates the database and role automatically with:

- database: `immirank`
- user: `immirank`
- password: `immirank`

If you are reusing an old Postgres volume from a different setup and the `immirank` role does not exist, connect with the role that owns that cluster and create it manually. For a fresh `docker compose up -d`, this is not needed.

```bash
docker exec -it immi-rank-postgres-1 psql -U immirank -d immirank
```

Then run the migration:

```bash
cd /Users/book/Projects/immi-rank/backend
dotnet ef database update --project src/ImmiRank.Data --startup-project src/ImmiRank.Api
```

Start the API:

```bash
dotnet run --project src/ImmiRank.Api
```

- API: `http://localhost:5001`
- Hangfire dashboard: `http://localhost:5001/hangfire`

### Terminal 3 — Frontend

```bash
cd /Users/book/Projects/immi-rank/frontend
npm run dev
```

- App: `http://localhost:5173`

---

## Running the tests

```bash
cd /Users/book/Projects/immi-rank/backend
dotnet test tests/ImmiRank.Tests
```

---

## Seeding data

The EOI score calculator works immediately with no data. Pool rank cards and charts require data in the database.

### Trigger a scrape manually

Once the Qlik dashboard click sequence is configured in `SkillSelectScraperJob.cs`:

```bash
curl -X POST http://localhost:5001/admin/scrape
```

Check progress in the Hangfire dashboard at `http://localhost:5001/hangfire`.

### Seed ANZSCO occupations

The `occupations` table must be populated before occupation autocomplete works. Load the MLTSSL/STSOL lists from DOHA and insert rows — there is no automated seed yet.

---

## Architecture

| Layer | Technology |
|---|---|
| Frontend | React 18 + TypeScript + Vite + Tailwind CSS + shadcn/ui + Recharts |
| Real-time | SignalR (live score recalculation on every profile change) |
| Backend | ASP.NET Core (.NET 8) |
| Scraper | Playwright (headless Chromium) + Hangfire (monthly job) |
| Database | PostgreSQL 16 |
| Cache | Redis 7 |
| Search | Elasticsearch 8.13 (ANZSCO occupation autocomplete) |

---

## Post-MVP notes

- **Qlik click sequence** — the scraper's `aria-label` selectors in `SkillSelectScraperJob.DownloadExcelAsync` need to be verified against the live Qlik dashboard before the scraper will work.
- **Excel column positions** — verify `ColSubclass`, `ColAnzsco`, `ColState`, `ColScore`, `ColEoiCount` constants in `ExcelParser.cs` against the actual downloaded file.
- **Regional study bonus** — not included (unverified against the official 189 points table).
