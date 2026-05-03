# ImmiRank — Design Spec

**Date:** 2026-05-03  
**Status:** Approved  
**Scope:** POC — EOI calculator + pool visualizer (no forum, no user accounts)

---

## 1. Problem

Skilled migration applicants in Australia have no easy way to see where their EOI score places them in the SkillSelect pool. The official DOHA dashboard (Qlik Sense) is hard to read, requires manual filtering, and gives no personalised ranking. ImmiRank solves this: enter your profile, get your score and pool position instantly.

---

## 2. Goals

- Calculate an accurate EOI score from a user's profile inputs
- Show pool position (percentile + raw counts) per visa type (189 / 190 / 491) sourced from real DOHA data
- Ingest monthly SkillSelect Excel data automatically via Playwright scraper
- POC is private (no auth, single user); public launch and monetisation deferred

---

## 3. Architecture

### Stack

| Layer | Technology |
|---|---|
| Frontend | React + Tailwind CSS + shadcn/ui |
| Backend | ASP.NET Core (.NET) |
| Real-time | SignalR (live score recalculation) |
| Scraper | Playwright (.NET) + Hangfire (job scheduling) |
| Database | PostgreSQL |
| Cache | Redis |
| Search / Autocomplete | Elasticsearch (ANZSCO occupation lookup) |

### Data Flow

```
Hangfire (1st of month)
  → Playwright navigates Qlik dashboard
  → Clicks through to Excel export, downloads file
  → .NET parses + normalises rows
  → Upserts into PostgreSQL
  → Refreshes Elasticsearch occupation index
  → Invalidates Redis pool snapshot cache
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
EOI counts per score band per visa type per round. Source: Excel `Points Score` + `EOI Count` columns.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| round_id | uuid FK → eoi_rounds | |
| visa_type | enum | 189 / 190 / 491 |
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
| visa_type | enum | 189 / 190 / 491 |
| anzsco_code | text | |
| state | text nullable | |
| cutoff_score | int | minimum score invited |
| invitations_issued | int | |

### `occupations`
ANZSCO reference table. Also the source for Elasticsearch index.

| Column | Type | Notes |
|---|---|---|
| code | text PK | ANZSCO code |
| title | text | e.g. "Software Engineer" |
| skill_level | int | 1–5 |
| on_mltssl | bool | eligible for 189 |
| on_stsol | bool | eligible for 190/491 |

---

## 5. EOI Score Calculator

Score is computed in-memory from user inputs — no user data is persisted in the POC.

### Input Fields

| Field | Options / Input | Points |
|---|---|---|
| Age | Number input | 18–24: 25, 25–32: 30, 33–39: 25, 40–44: 15, 45+: 0 |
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

Two-panel layout: profile form (left, ~420px) and results (right, flex).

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

- Bar chart: X-axis = score band (65–100+), Y-axis = EOI count
- User's band highlighted in amber
- Bands above user in green, below in indigo
- Stat cards below chart: EOIs above / at band / below / percentile
- Invitation round context strip: last cutoff, invitations issued, invited indicator

**Percentile formula:** `(EOIs strictly above user score) / total pool × 100`

---

## 7. Scraper Design

### Trigger
Hangfire recurring job — fires on the 1st of each month. Can also be manually triggered via an admin endpoint.

### Process
1. Playwright launches a headless Chromium browser
2. Navigates to the Qlik dashboard URL (anonymous access — no login)
3. Navigates to the data table sheet (tab click sequence recorded during initial setup)
4. Clicks the Excel export button
5. Waits for download, saves to temp path
6. .NET reads the Excel using a library (e.g. EPPlus or ClosedXML)
7. Normalises rows: maps columns to `pool_snapshots` schema
8. Upserts into PostgreSQL (insert or update on round_id + visa_type + anzsco_code + score_band + state)
9. Refreshes Elasticsearch index from `occupations` + new round data
10. Invalidates Redis keys for pool snapshots

### Failure Handling
- If Playwright navigation fails (Qlik UI changed), job logs error and sends an alert (log entry / email TBD)
- No silent failure — scraper errors surface visibly so the admin can manually re-trigger or investigate

---

## 8. Redis Cache Strategy

| Key pattern | TTL | Content |
|---|---|---|
| `pool:{visa_type}:{anzsco_code}:{state}:{round_id}` | 24 hr | Full score band array for that occupation/visa/state |
| `latest_round_id` | 1 hr | ID of the most recent eoi_round |

Cache is invalidated on successful scraper upsert.

---

## 9. Elasticsearch

Scoped to occupation autocomplete only in POC.

- Index: `occupations`
- Fields indexed: `code`, `title`, `skill_level`, `on_mltssl`, `on_stsol`
- Query: prefix/fuzzy match on `title` and exact match on `code`
- Returns: code + title + list eligibility flags

---

## 10. Out of Scope (POC)

- User accounts / authentication
- Saved profiles
- Community forum
- Monetisation features
- Trend / historical analysis charts (data will accumulate; charts added post-POC)
- Regional study bonus (not confirmed in official 189 points table — requires verification before inclusion)
- Mobile-optimised layout

---

## 11. Open Questions

1. **Regional study bonus** — user's source lists +5 pts for studying in a regional area (e.g. Adelaide). Not found in official 189 points table. Verify against current DOHA legislation before including.
2. **Qlik navigation sequence** — exact tab/button click path needs to be recorded once against the live dashboard before the scraper can be built.
3. **Data licensing** — confirm DOHA's terms for redistributing or displaying SkillSelect data before any public launch.
