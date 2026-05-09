import type { EoiScoreBreakdown } from '../types/eoi';

const LABELS: [keyof EoiScoreBreakdown, string][] = [
  ['age',                'Age'],
  ['english',            'English'],
  ['education',          'Education'],
  ['specialistEducation','Specialist education (STEM/ICT)'],
  ['australianStudy',    'Australian study (≥ 2 yrs)'],
  ['professionalYear',   'Professional Year'],
  ['naatiCcl',           'NAATI CCL'],
  ['workExperience',     'Work experience (combined)'],
  ['partner',            'Partner / Single'],
];

export function PointsBreakdown({ breakdown }: { breakdown: EoiScoreBreakdown }) {
  return (
    <div className="rounded-lg overflow-hidden border border-border text-xs">
      {LABELS.map(([key, label]) => (
        <div
          key={key}
          className="flex justify-between px-3 py-2 border-b border-border last:border-0"
        >
          <span className="text-muted-foreground">{label}</span>
          <span className={breakdown[key] > 0 ? 'text-green-600 font-medium' : 'text-muted-foreground'}>
            +{breakdown[key]}
          </span>
        </div>
      ))}
    </div>
  );
}
