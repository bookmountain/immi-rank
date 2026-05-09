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
  { type: '189', label: 'Visa 189', stateKey: null as null, color: 'border-green-500/30 bg-green-500/5' },
  { type: '190', label: 'Visa 190', stateKey: 'targetState' as const, color: 'border-amber-500/30 bg-amber-500/5' },
  { type: '491', label: 'Visa 491', stateKey: 'targetState' as const, color: 'border-violet-500/30 bg-violet-500/5' },
];

export function ScorePanel({ profile, scoreResult }: Props) {
  const [poolResults, setPoolResults] = useState<Record<string, PoolRankResult | null>>({});
  const [selectedVisa, setSelectedVisa] = useState('189');

  useEffect(() => {
    if (!scoreResult || !profile.anzscoCode) return;

    VISA_CONFIGS.forEach(async ({ type, stateKey }) => {
      const state = stateKey ? profile[stateKey] : null;
      if (type !== '189' && !state) return;
      try {
        const result = await getPoolRank(type, profile.anzscoCode, scoreResult.totalScore, state);
        setPoolResults(prev => ({ ...prev, [type]: result }));
      } catch {
        setPoolResults(prev => ({ ...prev, [type]: null }));
      }
    });
  }, [profile.anzscoCode, profile.targetState, scoreResult]);

  const score = scoreResult?.totalScore ?? 0;

  return (
    <div className="p-5 space-y-5 overflow-y-auto">
      {/* Score hero */}
      <div className="rounded-xl border border-indigo-500/30 bg-indigo-500/10 p-5 text-center">
        <p className="text-xs uppercase tracking-widest text-muted-foreground">Your EOI Score</p>
        <p className="text-6xl font-bold text-indigo-300 leading-none mt-1">{score}</p>
        <p className="text-xs text-muted-foreground mt-1">Live · updates as you type</p>
        {scoreResult?.ageWarning && (
          <p className="mt-2 text-xs text-amber-400">⚠ {scoreResult.ageWarning}</p>
        )}
      </div>

      {/* Pool position cards */}
      <div>
        <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground mb-2">
          Pool Position (latest round)
        </p>
        <div className="grid grid-cols-3 gap-3">
          {VISA_CONFIGS.map(({ type, label, stateKey, color }) => {
            const state = stateKey ? profile[stateKey] : null;
            const cardLabel = state ? `${label} · ${state}` : label;
            return (
              <button key={type} type="button" onClick={() => setSelectedVisa(type)}>
                <VisaPositionCard
                  visaLabel={cardLabel}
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
          userScore={scoreResult.totalScore}
          visaLabel={VISA_CONFIGS.find(v => v.type === selectedVisa)!.label}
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
