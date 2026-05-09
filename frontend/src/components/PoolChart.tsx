import {
  Bar, BarChart, CartesianGrid, Cell,
  ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts';
import type { ScoreBandData } from '../types/eoi';

interface Props {
  bands: ScoreBandData[];
  userScore: number;
  visaLabel: string;
}

export function PoolChart({ bands, userScore, visaLabel }: Props) {
  const totalPool = bands.reduce((s, b) => s + b.eoiCount, 0);
  const eoisAbove = bands.filter(b => b.scoreBand > userScore).reduce((s, b) => s + b.eoiCount, 0);
  const eoisAt    = bands.filter(b => b.scoreBand === userScore).reduce((s, b) => s + b.eoiCount, 0);
  const eoisBelow = bands.filter(b => b.scoreBand < userScore).reduce((s, b) => s + b.eoiCount, 0);

  const getColor = (scoreBand: number) => {
    if (scoreBand === userScore) return '#d97706';
    if (scoreBand > userScore)  return '#22c55e';
    return '#6366f1';
  };

  return (
    <div className="space-y-3">
      <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
        {visaLabel} Pool Distribution
      </p>

      <ResponsiveContainer width="100%" height={160}>
        <BarChart data={bands} margin={{ top: 8, right: 4, left: -20, bottom: 0 }}>
          <CartesianGrid strokeDasharray="3 3" stroke="rgba(255,255,255,0.06)" />
          <XAxis dataKey="scoreBand" tick={{ fontSize: 10, fill: '#64748b' }} />
          <YAxis tick={{ fontSize: 10, fill: '#64748b' }} />
          <Tooltip
            contentStyle={{ background: '#1e293b', border: '1px solid rgba(255,255,255,0.1)', fontSize: 12 }}
            formatter={(v: number) => [v.toLocaleString(), 'EOIs']}
          />
          <Bar dataKey="eoiCount" radius={[3, 3, 0, 0]}>
            {bands.map(b => (
              <Cell key={b.scoreBand} fill={getColor(b.scoreBand)} />
            ))}
          </Bar>
        </BarChart>
      </ResponsiveContainer>

      <div className="grid grid-cols-4 gap-2 text-center text-xs">
        {[
          { label: 'Above you', value: eoisAbove, color: 'text-green-400' },
          { label: 'Your band', value: eoisAt,    color: 'text-amber-400' },
          { label: 'Below you', value: eoisBelow, color: 'text-indigo-400' },
          { label: 'Total pool', value: totalPool, color: 'text-foreground' },
        ].map(({ label, value, color }) => (
          <div key={label} className="rounded border border-border bg-muted/20 py-2">
            <p className="text-muted-foreground">{label}</p>
            <p className={`font-bold mt-0.5 ${color}`}>{value.toLocaleString()}</p>
          </div>
        ))}
      </div>
    </div>
  );
}
