# ImmiRank

SkillSelect EOI calculator and pool visualizer for Australian skilled migration visas (189 / 190 / 491).

Enter your profile, get your EOI score live, and see where you rank in the current SkillSelect pool.

---

## Architecture Overview

```mermaid
graph TB
    subgraph Frontend["Frontend (React + Vite)"]
        App[App.tsx]
        PF[ProfileForm]
        SP[ScorePanel]
        PC[PoolChart]
        VPC[VisaPositionCard]
        PB[PointsBreakdown]
        PFields[PartnerFields]
        Hook[useEoiScore Hook]

        App --> PF
        App --> SP
        SP --> PC
        SP --> VPC
        SP --> PB
        PF --> PFields
        App --> Hook
    end

    subgraph Backend["Backend (ASP.NET Core 8)"]
        PoolCtrl[PoolController]
        OccCtrl[OccupationsController]
        Hub[EoiScoreHub - SignalR]
        Calc[EoiScoreCalculator]
        Rank[PoolRankingService]
        Cache[PoolCacheService]
        Search[OccupationSearchService]
    end

    subgraph Jobs["Scheduled Jobs (Hangfire)"]
        Scraper[SkillSelectScraperJob]
        Parser[CsvParser / ExcelParser]
    end

    subgraph Infra["Infrastructure (Docker)"]
        PG[(PostgreSQL 16)]
        Redis[(Redis 7)]
        ES[(Elasticsearch 8.13)]
    end

    subgraph External["External Data Source"]
        Qlik[Qlik Dashboard<br/>SkillSelect EOI Data]
    end

    Hook -- SignalR WebSocket --> Hub
    SP -- REST GET --> PoolCtrl
    PF -- REST GET --> OccCtrl

    Hub --> Calc
    PoolCtrl --> Rank
    PoolCtrl --> Cache
    OccCtrl --> Search

    Rank --> PG
    Cache --> Redis
    Cache --> PG
    Search --> ES

    Scraper -- Playwright --> Qlik
    Scraper --> Parser
    Parser -- upsert --> PG

    style Frontend fill:#eff6ff,stroke:#3b82f6,color:#1e3a5f
    style Backend fill:#f0fdf4,stroke:#22c55e,color:#14532d
    style Jobs fill:#fefce8,stroke:#eab308,color:#713f12
    style Infra fill:#fdf4ff,stroke:#a855f7,color:#581c87
    style External fill:#fff7ed,stroke:#f97316,color:#7c2d12
```

---

## Data Flow

```mermaid
sequenceDiagram
    participant Qlik as Qlik Dashboard (DOHA)
    participant Scraper as SkillSelectScraperJob
    participant CSV as CsvParser
    participant DB as PostgreSQL
    participant Redis as Redis Cache
    participant API as REST / SignalR
    participant UI as React Frontend

    Note over Qlik: Australian Department of<br/>Employment Qlik dashboard

    Scraper->>Qlik: 1. Navigate to EOI Parameters sheet
    Scraper->>Qlik: 2. Toggle Occupations + Points columns
    Note over Scraper,Qlik: Current export is all states combined.<br/>State cannot be derived after export.
    Scraper->>Qlik: 3. Optional future path: apply Nominated State filter
    Scraper->>Qlik: 4. Navigate to Results Table
    Scraper->>Qlik: 5. Right-click → "Export data"
    Qlik-->>Scraper: Download CSV/XLSX file
    Scraper->>CSV: Parse CSV rows
    CSV-->>Scraper: ParsedPoolRow[]
    Scraper->>DB: Upsert EoiRound + PoolSnapshots

    UI->>API: User fills profile form
    API->>DB: Query pool_snapshots for visa/occupation
    DB-->>API: Score band distribution
    API->>Redis: Cache result (24h TTL)
    API-->>UI: PoolRankResult (percentile, EOIs above, cutoff)

    UI->>API: Profile changes (SignalR)
    API-->>UI: ScoreUpdated (live recalculation)
```

---

## Project Structure

```mermaid
graph LR
    subgraph root["/immi-rank"]
        DC[docker-compose.yml]
        README[README.md]
    end

    subgraph backend["/backend"]
        subgraph api["/src/ImmiRank.Api"]
            Controllers
            Hubs
            Jobs
            Services
            Models
            Program[Program.cs]
        end
        subgraph data["/src/ImmiRank.Data"]
            Entities
            Migrations
            DbContext[AppDbContext.cs]
        end
        subgraph tests["/tests/ImmiRank.Tests"]
            UnitTests[Unit Tests]
            Fixtures
        end
    end

    subgraph frontend["/frontend"]
        subgraph src["/src"]
            Components["components"]
            UILib["components/ui"]
            HooksDir["hooks"]
            Lib["lib"]
            Types["types"]
        end
        ViteConfig["vite.config.ts"]
        TailwindConfig["tailwind.config.ts"]
    end

    root --> backend
    root --> frontend

    style root fill:#f8fafc,stroke:#94a3b8,color:#334155
    style backend fill:#f0fdf4,stroke:#22c55e,color:#14532d
    style frontend fill:#eff6ff,stroke:#3b82f6,color:#1e3a5f
    style api fill:#dcfce7,stroke:#4ade80,color:#14532d
    style data fill:#dcfce7,stroke:#4ade80,color:#14532d
    style tests fill:#dcfce7,stroke:#4ade80,color:#14532d
    style src fill:#dbeafe,stroke:#60a5fa,color:#1e3a5f
```

---

## Where Does the Data Come From?

ImmiRank sources immigration data from two places:

### 1. SkillSelect EOI Pool Data (automated + manual)

The primary data source is the **Australian Department of Employment's Qlik dashboard**:

```
https://api.dynamic.reports.employment.gov.au/anonap/extensions/
  hSKLS02_SkillSelect_EOI_Data/hSKLS02_SkillSelect_EOI_Data.html
```

The Qlik dashboard has 4 sheets:

| Sheet | Name | Purpose |
|-------|------|---------|
| 1 | Dashboard Overview | Landing page with data currency info |
| 2 | EOI Parameters | Month selection, visa type filters, column toggles |
| 3 | Results Table | The actual data table (exportable) |
| 4 | Help and How To's | Export instructions, field glossary |

**`SkillSelectScraperJob`** runs via Playwright (headless Chromium) and:

1. Navigates to the **EOI Parameters** sheet (click `Next`)
2. Toggles **Occupations** and **Points** as additional columns
3. Navigates to the **Results Table** sheet (click `Next`)
4. Right-clicks the table → **"Export data"** → downloads a **CSV**
5. **`CsvParser`** extracts from each row:
   - Visa type (`189PTS` → `189`, `190SAS` → `190`, `491FSR`/`491SNR` → `491`)
   - ANZSCO code (first 6 digits from "261313 Software Engineer")
   - Points score band (65, 70, 75, ...)
   - EOI count (`<20` values are approximated as 10)
6. Upserts an `EoiRound` and `PoolSnapshot` rows into PostgreSQL

**Schedule:** Runs automatically on the **1st of each month** via Hangfire cron job.

**Manual trigger:**

```bash
curl -X POST http://localhost:5001/admin/scrape
```

Monitor progress at `http://localhost:5001/hangfire`.

#### State-Level Pool Data

The current automated scrape stores occupation-level pool counts for all states combined. This is because the SkillSelect Qlik export can only include two additional dimensions at once, and ImmiRank currently needs both:

- `Occupations` to preserve the ANZSCO breakdown
- `Points` to preserve the score-band breakdown

That exported dataset has no state dimension, so state-level counts cannot be recovered later by post-processing. The database, cache, parser, and `/api/pool/{visaType}/{anzscoCode}?state=Y` endpoint are already shaped to store and query `state`, but they only return state-specific rankings when state-specific rows have been ingested.

The intended architecture for state-specific 190/491 rankings is a second scrape mode:

1. Keep `Occupations` and `Points` selected.
2. Apply a `Nominated State` filter in the Qlik dashboard, for example `SA`.
3. Export the results table.
4. Stamp each parsed row with the active state filter before upserting.
5. Repeat for each supported state or territory.

If the dashboard exposes `Nominated State` only as an additional column and not as a filter, then a `Nominated State + Points` export would lose the occupation dimension. In that case, SkillSelect cannot provide occupation-specific state rankings through the current export model.

### 2. ANZSCO Occupation List (seeded)

Occupation codes and titles come from the **Department of Home Affairs (DOHA)** skilled occupation lists:

- **MLTSSL** (Medium and Long-term Strategic Skills List) - eligible for visa 189
- **STSOL** (Short-term Skilled Occupation List) - eligible for visa 190/491

Seed 116 common occupations + index into Elasticsearch for autocomplete:

```bash
curl -X POST http://localhost:5001/admin/seed-occupations
```

### 3. Sample Pool Data (for development)

Seed realistic sample pool distributions for all occupations:

```bash
curl -X POST http://localhost:5001/admin/seed-pool
```

This creates score band distributions (65--100 pts) across all visa types and states, plus invitation round cutoff data. Use this to test the app before the real scraper runs.

### 3. Score Calculation (built-in logic)

The EOI points calculation in `EoiScoreCalculator.cs` implements the official DoHA points table:

| Category | Max Points |
|----------|-----------|
| Age | 30 |
| English (PTE/IELTS) | 20 |
| Education | 20 |
| Specialist Education (STEM/ICT) | 10 |
| Australian Study (2+ years) | 5 |
| Professional Year | 5 |
| NAATI CCL | 5 |
| Work Experience (overseas + AU, capped) | 20 |
| Partner Status | 10 |

---

## Tech Stack

| Layer | Technology |
|---|---|
| Frontend | React 19 + TypeScript + Vite + Tailwind CSS 4 + shadcn/ui + Recharts |
| Real-time | SignalR (live score recalculation on every profile change) |
| Backend | ASP.NET Core (.NET 8) |
| Scraper | Playwright (headless Chromium) + Hangfire (monthly cron on 1st) |
| Database | PostgreSQL 16 (EF Core + snake_case conventions) |
| Cache | Redis 7 (24h TTL for pool data, 1h for round IDs) |
| Search | Elasticsearch 8.13 (ANZSCO occupation autocomplete) |

---

## Database Schema

```mermaid
erDiagram
    eoi_rounds {
        uuid id PK
        date release_date UK
        string label
        timestamptz scraped_at
    }

    pool_snapshots {
        uuid id PK
        uuid round_id FK
        varchar3 visa_type
        string anzsco_code
        string state "nullable"
        int score_band
        int eoi_count
    }

    invitation_rounds {
        uuid id PK
        uuid round_id FK
        varchar3 visa_type
        string anzsco_code
        string state "nullable"
        int cutoff_score
        int invitations_issued
    }

    occupations {
        string6 code PK
        string title
        int skill_level
        bool on_mltssl
        bool on_stsol
    }

    eoi_rounds ||--o{ pool_snapshots : "has many"
    eoi_rounds ||--o{ invitation_rounds : "has many"
```

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)

---

## Getting Started

### 1. Start infrastructure

```bash
docker compose up -d
```

This project uses the shared Postgres container named `shared-postgres`, exposed on host port `5433` with the `postgres/postgres` local credentials. `docker compose up -d` starts only the project Redis and Elasticsearch services.

Wait ~15 seconds for Elasticsearch, then verify:

```bash
curl -s http://localhost:9200/_cluster/health | grep status
# Expected: "status":"green" or "status":"yellow"
```

### 2. Run database migrations

Create the app database in `shared-postgres` if it does not already exist:

```bash
docker exec shared-postgres psql -U postgres -d postgres -c 'CREATE DATABASE immirank;'
```

Apply migrations:

```bash
cd backend
dotnet ef database update --project src/ImmiRank.Data --startup-project src/ImmiRank.Api
```

### 3. Start the backend

```bash
cd backend
dotnet run --project src/ImmiRank.Api
```

- API: `http://localhost:5001`
- Hangfire dashboard: `http://localhost:5001/hangfire`
- Swagger: `http://localhost:5001/swagger`

### 4. Start the frontend

```bash
cd frontend
npm install
npm run dev
```

- App: `http://localhost:5173`

---

## API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/api/pool/{visaType}/{anzscoCode}?userScore=X&state=Y` | Get pool rank and distribution |
| `GET` | `/api/occupations?q=query` | Search ANZSCO occupations |
| `POST` | `/admin/scrape` | Trigger Qlik dashboard scrape (Hangfire background job) |
| `POST` | `/admin/seed-occupations` | Seed 116 ANZSCO occupations + index into Elasticsearch |
| `POST` | `/admin/seed-pool` | Seed sample pool data for development |
| WebSocket | `/hubs/eoi-score` | SignalR hub for live score updates |

---

## Running Tests

```bash
cd backend
dotnet test tests/ImmiRank.Tests
```

Covers: score calculation (age, English, education, work experience, partner), pool ranking (percentile, invitation likelihood), and CSV parsing (visa type mapping, ANZSCO extraction, `<20` handling).

---

## Updating the Scraper

If the Qlik dashboard changes its layout or selectors, run the discovery script to inspect the current DOM:

```bash
cd scripts
npm install
npx playwright install chromium
node discover-qlik.mjs
```

This opens a **visible** browser, navigates through all sheets, takes screenshots, and dumps every interactive element to `scripts/discovery/`. Use the output to update selectors in `SkillSelectScraperJob.cs`.

---

## Post-MVP Notes

- **Nominated State data** -- the current scrape exports all states combined. State-specific rankings require separate state-filtered scrape passes while keeping Occupations + Points selected.
- **Regional study bonus** -- not implemented (unverified against the official 189 points table).
- **Filter pane selectors** -- the scraper attempts to filter visa types on the Parameters page, but the Qlik filter pane selectors may need tuning after a live test run.
