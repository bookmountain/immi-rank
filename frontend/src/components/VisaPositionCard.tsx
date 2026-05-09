import { Badge } from '@/components/ui/badge';
import type { PoolRankResult } from '../types/eoi';

interface Props {
  visaLabel: string;
  rankResult: PoolRankResult | null;
  loading: boolean;
  colorClass: string;
}

export function VisaPositionCard({ visaLabel, rankResult, loading, colorClass }: Props) {
  return (
    <div className={`rounded-lg border p-4 ${colorClass}`}>
      <p className="text-xs font-semibold uppercase tracking-wide mb-1">{visaLabel}</p>
      {loading || !rankResult ? (
        <p className="text-2xl font-bold">—</p>
      ) : (
        <>
          <p className="text-2xl font-bold">Top {rankResult.percentileFromTop.toFixed(1)}%</p>
          <p className="text-xs text-muted-foreground mt-1">
            {rankResult.eoisAbove.toLocaleString()} EOIs above you ·{' '}
            {rankResult.totalPool.toLocaleString()} total
          </p>
          {rankResult.lastCutoffScore && (
            <p className="text-xs text-muted-foreground">
              Last cutoff: {rankResult.lastCutoffScore} pts
              {rankResult.lastRoundDate && ` · ${rankResult.lastRoundDate}`}
            </p>
          )}
          {rankResult.wouldHaveBeenInvited && (
            <Badge variant="outline" className="mt-2 text-green-700 border-green-300 bg-green-50">
              ✓ Would have been invited
            </Badge>
          )}
        </>
      )}
    </div>
  );
}
