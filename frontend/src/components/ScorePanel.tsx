import { useEffect, useState } from 'react';
import { getPoolRank } from '../lib/api';
import type { EoiProfile, EoiScoreResult, PoolRankResult } from '../types/eoi';
import { PointsBreakdown } from './PointsBreakdown';
import { PoolChart } from './PoolChart';
import { VisaPositionCard } from './VisaPositionCard';

interface Props {
  profile: EoiProfile;
  scoreResult: EoiScoreResult | null;
}

const VISA_CONFIGS = [
  { type: '189', label: 'Visa 189', scoreBonus: 0, color: 'border-green-200 bg-green-50' },
  { type: '190', label: 'Visa 190 all states', scoreBonus: 5, color: 'border-amber-200 bg-amber-50' },
  { type: '491SNR', label: 'Visa 491 state nominated', scoreBonus: 15, color: 'border-violet-200 bg-violet-50' },
  { type: '491FSR', label: 'Visa 491 family sponsored', scoreBonus: 15, color: 'border-sky-200 bg-sky-50' },
];

export function ScorePanel({ profile, scoreResult }: Props) {
  const [poolResults, setPoolResults] = useState<Record<string, PoolRankResult | null>>({});
  const [selectedVisa, setSelectedVisa] = useState('189');

  useEffect(() => {
    let cancelled = false;

    async function loadPoolResults() {
      if (!scoreResult || !profile.anzscoCode) {
        if (!cancelled) setPoolResults({});
        return;
      }

      const entries = await Promise.all(
        VISA_CONFIGS.map(async ({ type, scoreBonus }) => {
          try {
            const result = await getPoolRank(type, profile.anzscoCode, scoreResult.totalScore + scoreBonus, null);
            return [type, result] as const;
          } catch {
            return [type, null] as const;
          }
        })
      );

      if (!cancelled) setPoolResults(Object.fromEntries(entries));
    }

    void loadPoolResults();
    return () => { cancelled = true; };
  }, [profile.anzscoCode, scoreResult]);

  const score = scoreResult?.totalScore ?? 0;
  const selectedConfig = VISA_CONFIGS.find(v => v.type === selectedVisa)!;

  return (
    <div className="p-5 space-y-5 overflow-y-auto">
      {/* Score hero */}
      <div className="rounded-xl border border-indigo-200 bg-indigo-50 p-5 text-center">
        <p className="text-xs uppercase tracking-widest text-muted-foreground">Your EOI Score</p>
        <p className="text-6xl font-bold text-indigo-600 leading-none mt-1">{score}</p>
        <p className="text-xs text-muted-foreground mt-1">Live · updates as you type</p>
        {scoreResult?.ageWarning && (
          <p className="mt-2 text-xs text-amber-600">⚠ {scoreResult.ageWarning}</p>
        )}
      </div>

      {/* Pool position cards */}
      <div>
        <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground mb-2">
          Pool Position (latest round)
        </p>
        <div className="grid grid-cols-2 xl:grid-cols-4 gap-3">
          {VISA_CONFIGS.map(({ type, label, color }) => {
            return (
              <button key={type} type="button" onClick={() => setSelectedVisa(type)}>
                <VisaPositionCard
                  visaLabel={label}
                  rankResult={poolResults[type] ?? null}
                  loading={!poolResults[type]}
                  colorClass={`${color} ${selectedVisa === type ? 'ring-1 ring-indigo-500' : ''}`}
                />
              </button>
            );
          })}
        </div>
      </div>

      {/* Chart for selected visa */}
      {poolResults[selectedVisa] && scoreResult && (
        <PoolChart
          bands={poolResults[selectedVisa]!.bands}
          userScore={scoreResult.totalScore + selectedConfig.scoreBonus}
          visaLabel={selectedConfig.label}
        />
      )}

      {/* Points breakdown */}
      {scoreResult && (
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground mb-2">
            Points Breakdown
          </p>
          <PointsBreakdown breakdown={scoreResult.breakdown} />
        </div>
      )}
    </div>
  );
}
