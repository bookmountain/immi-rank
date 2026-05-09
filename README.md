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
        Parser[ExcelParser]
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
    participant Excel as ExcelParser
    participant DB as PostgreSQL
    participant Redis as Redis Cache
    participant API as REST / SignalR
    participant UI as React Frontend

    Note over Qlik: Australian Department of<br/>Employment Qlik dashboard

    Scraper->>Qlik: Navigate via Playwright (headless Chromium)
    Qlik-->>Scraper: Download Excel file
    Scraper->>Excel: Parse workbook (ClosedXML)
    Excel-->>Scraper: ParsedPoolRow[]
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
            Components[/components]
            UILib[/components/ui]
            HooksDir[/hooks]
            Lib[/lib]
            Types[/types]
        end
        ViteConfig[vite.config.ts]
        TailwindConfig[tailwind.config.ts]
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

### 1. SkillSelect EOI Pool Data (automated)

The primary data source is the **Australian Department of Employment's Qlik dashboard**:

```
https://api.dynamic.reports.employment.gov.au/anonap/extensions/
  hSKLS02_SkillSelect_EOI_Data/hSKLS02_SkillSelect_EOI_Data.html
```

A **Hangfire scheduled job** (`SkillSelectScraperJob`) runs monthly on the 1st and:

1. Launches a **headless Chromium browser** via Playwright
2. Navigates the Qlik dashboard (clicks through sheets)
3. Downloads the EOI data as an **Excel file**
4. **ExcelParser** reads the workbook with ClosedXML and extracts:
   - Visa subclass (189 / 190 / 491)
   - ANZSCO occupation code
   - State (for 190/491)
   - Score band (65, 70, 75, ...)
   - EOI count at that band
5. Upserts an `EoiRound` and its `PoolSnapshot` rows into PostgreSQL

You can also trigger a scrape manually:

```bash
curl -X POST http://localhost:5001/admin/scrape
```

### 2. ANZSCO Occupation List (manual seed)

Occupation codes and titles come from the **Department of Home Affairs (DOHA)** skilled occupation lists:

- **MLTSSL** (Medium and Long-term Strategic Skills List) - eligible for visa 189
- **STSOL** (Short-term Skilled Occupation List) - eligible for visa 190/491

These must be manually inserted into the `occupations` table. There is no automated seed yet. Once populated, occupations are indexed into **Elasticsearch** for autocomplete search.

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
| Scraper | Playwright (headless Chromium) + Hangfire (monthly cron) |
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

Wait ~15 seconds for Elasticsearch, then verify:

```bash
curl -s http://localhost:9200/_cluster/health | grep status
# Expected: "status":"green" or "status":"yellow"
```

### 2. Run database migrations

The compose setup creates the database automatically (`immirank` / `immirank` / `immirank`).

If reusing an old Postgres volume where the `immirank` role doesn't exist, create it manually:

```bash
docker exec -it immi-rank-postgres-1 psql -U immirank -d immirank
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
| `POST` | `/admin/scrape` | Trigger manual data scrape |
| WebSocket | `/hubs/eoi-score` | SignalR hub for live score updates |

---

## Running Tests

```bash
cd backend
dotnet test tests/ImmiRank.Tests
```

Covers: score calculation (age, English, education, work experience, partner), pool ranking (percentile, invitation likelihood), and Excel parsing.

---

## Post-MVP Notes

- **Qlik click sequence** -- the scraper's `aria-label` selectors in `SkillSelectScraperJob.DownloadExcelAsync` need to be verified against the live Qlik dashboard.
- **Excel column positions** -- verify `ColSubclass`, `ColAnzsco`, `ColState`, `ColScore`, `ColEoiCount` constants in `ExcelParser.cs` against the actual downloaded file.
- **Regional study bonus** -- not implemented (unverified against the official 189 points table).
- **Occupation seed** -- needs an automated seed script from DOHA MLTSSL/STSOL CSV exports.
