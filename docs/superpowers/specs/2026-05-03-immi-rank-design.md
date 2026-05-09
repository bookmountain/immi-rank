# ImmiRank — Software Design Document

**Created:** 2026-05-03  
**Last Updated:** 2026-05-09  
**Status:** Active — POC implemented  
**Scope:** POC — EOI calculator + pool visualizer (no forum, no user accounts)

---

## 1. Problem

Skilled migration applicants in Australia have no easy way to see where their EOI score places them in the SkillSelect pool. The official DOHA dashboard (Qlik Sense) is hard to read, requires manual filtering, and gives no personalised ranking. ImmiRank solves this: enter your profile, get your score and pool position instantly.

---

## 2. Goals

- Calculate an accurate EOI score from a user's profile inputs
- Show pool position (percentile + raw counts) per visa type (189 / 190 / 491) sourced from real DOHA data
- Ingest monthly SkillSelect CSV data automatically via Playwright scraper
- Persist user profile locally (localStorage) for convenience; no server-side user data in POC
- POC is private (no auth, single user); public launch and monetisation deferred

---

## 3. Architecture

### Stack

| Layer | Technology |
|---|---|
| Frontend | React 19 + TypeScript + Vite + Tailwind CSS 4 + shadcn/ui + Recharts |
| Backend | ASP.NET Core (.NET 8) |
| Real-time | SignalR (live score recalculation on every profile change) |
| Scraper | Playwright (.NET, headless Chromium) + Hangfire (monthly cron on 1st) |
| Database | PostgreSQL 16 (EF Core + snake_case conventions) |
| Cache | Redis 7 (24h TTL for pool data, 1h for round IDs) |
| Search / Autocomplete | Elasticsearch 8.13 (ANZSCO occupation lookup) |

### Data Flow

```
Hangfire cron (1st of month) or manual POST /admin/scrape
  → Playwright navigates Qlik dashboard (4 sheets)
  → Sheet 2: toggles Occupations + Points columns
  → Sheet 3: right-clicks Results Table → "Export data"
  → Downloads CSV file
  → CsvParser extracts visa type, ANZSCO code, score band, EOI count
  → Upserts EoiRound + PoolSnapshot rows into PostgreSQL
  → Refreshes Elasticsearch occupation index
  → Frontend picks up new data on next load
```

---

## 4. Data Model (PostgreSQL)

### `eoi_rounds`
One row per monthly data release.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| release_date | date | e.g. 2026-04-01 |
| label | text | e.g. "April 2026" |
| scraped_at | timestamptz | |

### `pool_snapshots`
EOI counts per score band per visa type per round. Source: CSV `Points` + `Count EOIs` columns.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| round_id | uuid FK → eoi_rounds | |
| visa_type | varchar(3) | "189" / "190" / "491" |
| anzsco_code | text | e.g. "261313" |
| state | text nullable | null for 189; SA/VIC/NSW… for 190/491 |
| score_band | int | 65, 70, 75, 80, 85, 90, 95, 100 |
| eoi_count | int | submitted EOIs in this band |

### `invitation_rounds`
Cutoff scores and invitation numbers from DOHA invitation round reports.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| round_id | uuid FK → eoi_rounds | |
| visa_type | varchar(3) | "189" / "190" / "491" |
| anzsco_code | text | |
| state | text nullable | |
| cutoff_score | int | minimum score invited |
| invitations_issued | int | |

### `occupations`
ANZSCO reference table (116 occupations seeded from MLTSSL/STSOL). Also the source for Elasticsearch index.

| Column | Type | Notes |
|---|---|---|
| code | text PK | 6-digit ANZSCO code |
| title | text | e.g. "Software Engineer" |
| skill_level | int | 1–5 |
| on_mltssl | bool | eligible for 189 |
| on_stsol | bool | eligible for 190/491 |

---

## 5. EOI Score Calculator

Score is computed in-memory from user inputs — no user data is persisted server-side. Profile is saved to localStorage on the client.

### Input Fields

| Field | Options / Input | Points |
|---|---|---|
| Age | NumberInput (numeric keyboard, digit-only) | 18–24: 25, 25–32: 30, 33–39: 25, 40–44: 15, 45+: 0 |
| Occupation | ANZSCO autocomplete (Elasticsearch) | — |
| English test | PTE or IELTS band inputs (L/R/S/W) | Superior (PTE 79+ / IELTS 8+): 20, Proficient (PTE 65+ / IELTS 7+): 10, Competent: 0 |
| Highest qualification | Dropdown | PhD: 20, Master/Bachelor/Diploma ≥2yr: 15, Diploma/Trade ≥1yr: 10 |
| Specialist education | Dropdown | AU Masters by research or PhD in STEM/ICT: +10 |
| Australian study (≥2 yrs in AU) | Yes/No toggle | Yes: +5 |
| Professional Year | Yes/No toggle | Yes: +5 |
| NAATI CCL accreditation | Yes/No toggle | Yes: +5 |
| Overseas skilled work exp (last 10 yrs) | Dropdown | 8+yr: 15, 5–7yr: 10, 3–4yr: 5, <3yr: 0 |
| Australian skilled work exp (last 10 yrs) | Dropdown | 8+yr: 20, 5–7yr: 15, 3–4yr: 10, 1–2yr: 5, <1yr: 0 |
| Partner status | Single / Has partner / Partner is AU/NZ PR-citizen | See below |
| Target state (190/491) | State dropdown | Not added to 189 score; used to filter 190/491 pool data |

**Work experience cap:** Overseas + Australian combined maximum is 20 points.

**Partner points:**
- Single, or partner is AU/NZ citizen/PR: +10
- Partner has competent English (PTE 50+ / IELTS 6+ each band): +5
- Partner has positive skills assessment in nominated occupation: +5
- Partner English + skills assessment: +10 (capped at 10)
- Partner without competent English: 0

**Visa-type bonus (added for pool comparison only, not base score):**
- 190 state nomination: +5
- 491 state/family sponsorship: +15

### Score Delivery

The frontend sends profile inputs to a SignalR hub. The hub recalculates the score on every change and pushes the result back in real time — no submit button.

---

## 6. Pool Position UI

### Layout

Two-panel layout: profile form (left, ~420px) and results (right, flex). Light theme throughout.

### Results Panel

1. **EOI Score hero** — large number, live via SignalR
2. **Pool position cards** — one per visa type (189, 190·SA, 491·SA), each showing:
   - Percentile (e.g. "Top 12%")
   - Last cutoff score and round date
   - "Would have been invited" indicator if score ≥ last cutoff
3. **Points breakdown table** — itemised list of every contributing factor
4. **Score improvement hint** — e.g. "1 yr AU work exp adds +5 pts → score 90, moves you to top 6%"
5. **Age warning** — if user is within 1 year of dropping an age band

### Pool Distribution Chart

Per visa type, per ANZSCO code:

- Bar chart (Recharts): X-axis = score band (65–100+), Y-axis = EOI count
- User's band highlighted in amber
- Bands above user in green, below in indigo
- Stat cards below chart: EOIs above / at band / below / percentile
- Invitation round context strip: last cutoff, invitations issued, invited indicator

**Percentile formula:** `(EOIs strictly above user score) / total pool × 100`

---

## 7. Scraper Design

### Discovery (2026-05-09)

The Qlik dashboard was investigated using a Playwright discovery script (`scripts/discover-qlik.mjs`) that navigates all 4 sheets in headed mode, screenshots each, and dumps interactive elements to JSON.

**Key findings:**
- The dashboard exports **CSV**, not Excel — the original spec assumed Excel/ClosedXML which was wrong
- Dashboard has **4 sheets**: Dashboard Overview → EOI Parameters → Results Table → Help and How To's
- Navigation between sheets uses `a:has-text('Next')` links
- Only **2 additional columns** can be toggled on the Parameters sheet — we chose Occupations + Points
- Export is via **right-click on the table → "Export data"** context menu item
- Per-state breakdown for 190/491 would require a separate scrape pass with Nominated State + Points columns (deferred)

### Data Source

**URL:** `https://api.dynamic.reports.employment.gov.au/anonap/extensions/hSKLS02_SkillSelect_EOI_Data/hSKLS02_SkillSelect_EOI_Data.html`

| Sheet | Name | Purpose |
|-------|------|---------|
| 1 | Dashboard Overview | Landing page with data currency info |
| 2 | EOI Parameters | Month selection, visa type filters, column toggles |
| 3 | Results Table | The actual data table (exportable as CSV) |
| 4 | Help and How To's | Export instructions, field glossary |

### Trigger
Hangfire recurring job — fires on the 1st of each month (`Cron.Monthly(1)`). Can also be manually triggered:

```bash
curl -X POST http://localhost:5001/admin/scrape
```

Monitor at `http://localhost:5001/hangfire`.

### Process (SkillSelectScraperJob.cs)

1. Playwright launches headless Chromium with `AcceptDownloads = true`, 1920×1080 viewport
2. Navigates to Qlik dashboard URL (anonymous access — no login)
3. Waits 5s for Qlik to render (JavaScript SPA)
4. **Sheet 2 (EOI Parameters):** clicks `a:has-text('Next')`
5. Attempts to select visa type filters (189PTS, 190SAS, 491FSR, 491SNR) via filter pane
6. Toggles **Occupations** and **Points** columns to "Yes"
7. **Sheet 3 (Results Table):** clicks `a:has-text('Next')`, waits for data rows
8. Right-clicks the table element
9. Clicks "Export data" in context menu, waits for download
10. Saves CSV to temp path

### CSV Parsing (CsvParser.cs)

Header-based column detection — finds column indices by matching header names:

- **Visa type mapping:** `189PTS` → `"189"`, `190SAS` → `"190"`, `491FSR`/`491SNR` → `"491"`. Unknown visa types are skipped.
- **ANZSCO extraction:** Takes first 6 digits from occupation field (e.g. `"261313 Software Engineer"` → `"261313"`)
- **Score band:** Parsed directly from `Points` column
- **EOI count:** `"<20"` values are approximated as `10`; all others parsed as integers
- **Nominated State:** Optional column — if present, extracted as `State` field

### Ingestion

- Finds or creates an `EoiRound` for the current month
- Loads all existing snapshots for the round in one query (batch efficiency)
- Upserts: updates `EoiCount` if snapshot exists, inserts new row otherwise
- Refreshes Elasticsearch occupation index from `occupations` table

### Failure Handling

- If Playwright navigation fails, job logs error and re-throws so Hangfire marks it as failed
- Temp CSV file is always cleaned up in `finally` block
- No silent failure — errors surface in Hangfire dashboard

---

## 8. Seed Data (Development)

Three admin endpoints for development without requiring the scraper:

### `POST /admin/seed-occupations`
Seeds 116 ANZSCO occupations from MLTSSL/STSOL lists (ICT, Engineering, Accounting, Health, Trades, Education, etc.) into PostgreSQL and indexes them into Elasticsearch for autocomplete.

### `POST /admin/seed-pool`
Generates realistic sample pool distributions for all seeded occupations across all visa types (189/190/491), states, and score bands (65–100). Creates an `EoiRound` for the current month with randomized but realistic EOI counts.

### `POST /admin/scrape`
Triggers the full Qlik scraper as a Hangfire background job.

---

## 9. Redis Cache Strategy

| Key pattern | TTL | Content |
|---|---|---|
| `pool:{visa_type}:{anzsco_code}:{state}:{round_id}` | 24 hr | Full score band array for that occupation/visa/state |
| `latest_round_id` | 1 hr | ID of the most recent eoi_round |

Cache key `latest_round_id` is deleted on successful scraper upsert (not FLUSHDB — that requires admin mode).

---

## 10. Elasticsearch

Scoped to occupation autocomplete only in POC.

- Index: `occupations`
- Document ID: ANZSCO `Code` (prevents duplicates on re-seed)
- Index management: delete + recreate on each seed to ensure clean state
- Fields indexed: `code`, `title`, `skill_level`, `on_mltssl`, `on_stsol`
- Query: prefix/fuzzy match on `title` and exact match on `code`
- Returns: code + title + list eligibility flags
- Null guard on `response.Hits` to handle missing index gracefully

---

## 11. Client-Side Persistence

Profile data is saved to `localStorage` under key `immirank-profile`:

- Loaded on app mount with fallback to `DEFAULT_PROFILE`
- Saved on every profile change via `useEffect`
- Survives page refresh — no login required for POC

---

## 12. Frontend Technical Decisions

### Tailwind CSS v4 + shadcn/ui Integration

shadcn/ui defines semantic colors as CSS custom properties (e.g. `--background`, `--popover`). Tailwind CSS v4 doesn't auto-discover these. Solution: `@theme inline` block in `index.css` maps every CSS variable to a Tailwind theme token:

```css
@theme inline {
  --color-background: hsl(var(--background));
  --color-foreground: hsl(var(--foreground));
  --color-popover: hsl(var(--popover));
  /* ... all semantic colors */
}
```

Without this, utility classes like `bg-popover` and `text-muted-foreground` silently fail — dropdowns render invisible.

### SignalR + React Strict Mode

React 18+ Strict Mode double-mounts components in development: mount → unmount → remount. This kills a SignalR connection mid-negotiation, causing `"connection stopped during negotiation"` errors.

**Solution:** Store the connection in a `useRef`. Only create the connection once. Never call `connection.stop()` in cleanup. The `startingRef` flag prevents concurrent `start()` calls from the double-mount.

### NumberInput Component

Browser `<input type="number">` with `value={number}` causes UX problems: leading zeros ("031" when typing "31"), negative values, and inability to delete the leading digit.

**Solution:** Custom `NumberInput` component using `type="text" inputMode="numeric"` with digit-only filtering (`raw.replace(/\D/g, '')`). Syncs from parent only when not focused to avoid cursor jumps.

### Light Theme

App uses light theme throughout. Removed `document.documentElement.classList.add('dark')` from `main.tsx`. All component colors use light-mode Tailwind classes (indigo-600, green-200, amber-200, violet-200 borders with -50 backgrounds).

---

## 13. Bugs Discovered & Resolved

| Bug | Root Cause | Fix |
|---|---|---|
| Dropdowns invisible | Tailwind v4 doesn't auto-map CSS variables | `@theme inline` block |
| SignalR negotiation error | React Strict Mode double-mount | Connection reuse via `useRef` |
| Occupation search NullRef | ES index didn't exist, `response.Hits` null | Index existence check + null guard |
| `relation "Occupations" does not exist` | Runtime DB config missing snake_case convention | Added `.UseSnakeCaseNamingConvention()` |
| Duplicate React keys (263113) | ES `IndexMany` without doc IDs | Use `Code` as document ID |
| Number input leading zeros | `type="number"` with numeric value | `NumberInput` component with `inputMode="numeric"` |
| Redis FLUSHDB error | Requires admin mode | Delete specific key instead |

---

## 14. Out of Scope (POC)

- User accounts / authentication
- Saved profiles (server-side)
- Community forum
- Monetisation features
- Trend / historical analysis charts (data will accumulate; charts added post-POC)
- Regional study bonus (not confirmed in official 189 points table — requires verification)
- Mobile-optimised layout
- Per-state 190/491 breakdown (requires second scrape pass with Nominated State column)

---

## 15. Resolved Questions

| Question | Resolution |
|---|---|
| Qlik navigation sequence | Discovered via Playwright script: 4 sheets, `a:has-text('Next')` navigation, right-click export |
| Export format | CSV (not Excel) — ClosedXML/EPPlus removed |
| Column toggle limit | Only 2 additional columns per export — chose Occupations + Points |
| Per-state data | Deferred — requires separate scrape pass with Nominated State + Points |

## 16. Open Questions

1. **Regional study bonus** — user's source lists +5 pts for studying in a regional area (e.g. Adelaide). Not found in official 189 points table. Verify against current DOHA legislation before including.
2. **Data licensing** — confirm DOHA's terms for redistributing or displaying SkillSelect data before any public launch.
3. **Filter pane selectors** — the scraper attempts to filter visa types on the Parameters page, but the Qlik filter pane selectors (`.qv-filterpane`, `[data-value*='...']`) may need tuning after a live test run against the real dashboard.
