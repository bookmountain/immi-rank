import type { OccupationResult, PoolRankResult } from '../types/eoi';

const API_ORIGIN = 'http://localhost:5001';
const BASE = `${API_ORIGIN}/api`;

export const HANGFIRE_DASHBOARD_URL = `${API_ORIGIN}/hangfire`;

export interface ScrapeJobResult {
  jobId: string;
}

export async function searchOccupations(q: string): Promise<OccupationResult[]> {
  if (q.length < 2) return [];
  try {
    const res = await fetch(`${BASE}/occupations?q=${encodeURIComponent(q)}`);
    if (!res.ok) return [];
    return res.json();
  } catch {
    return [];
  }
}

export async function getPoolRank(
  visaType: string,
  anzscoCode: string,
  userScore: number,
  state: string | null
): Promise<PoolRankResult> {
  const params = new URLSearchParams({ userScore: String(userScore) });
  if (state) params.set('state', state);
  const res = await fetch(`${BASE}/pool/${visaType}/${anzscoCode}?${params}`);
  if (!res.ok) throw new Error('Pool rank fetch failed');
  return res.json();
}

export async function triggerScrape(): Promise<ScrapeJobResult> {
  const res = await fetch(`${API_ORIGIN}/admin/scrape`, { method: 'POST' });
  if (!res.ok) throw new Error('Scrape trigger failed');
  return res.json();
}
