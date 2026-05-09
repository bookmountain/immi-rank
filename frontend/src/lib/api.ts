import type { OccupationResult, PoolRankResult } from '../types/eoi';

const BASE = 'http://localhost:5001/api';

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
