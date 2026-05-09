import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import type { EoiProfile, EnglishTestInput } from '../types/eoi';

interface Props {
  profile: EoiProfile;
  onChange: (patch: Partial<EoiProfile>) => void;
}

export function PartnerFields({ profile, onChange }: Props) {
  const pd = profile.partnerDetails ?? {
    englishTest: { testType: 'PTE', listening: 0, reading: 0, speaking: 0, writing: 0 },
    hasSkillsAssessment: false,
  };

  const patchPartner = (patch: Partial<typeof pd>) =>
    onChange({ partnerDetails: { ...pd, ...patch } });

  const patchEnglish = (patch: Partial<EnglishTestInput>) =>
    patchPartner({ englishTest: { ...pd.englishTest!, ...patch } });

  return (
    <div className="rounded-lg border border-indigo-500/20 bg-indigo-500/5 p-4 space-y-3">
      <p className="text-xs font-semibold uppercase tracking-wide text-indigo-300">
        Partner Details
      </p>

      <div>
        <Label className="text-xs text-muted-foreground">Partner's English Test</Label>
        <div className="grid grid-cols-2 gap-2 mt-1">
          <Select
            value={pd.englishTest?.testType ?? 'PTE'}
            onValueChange={v => patchEnglish({ testType: v as 'PTE' | 'IELTS' })}
          >
            <SelectTrigger className="h-8 text-xs"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="PTE">PTE</SelectItem>
              <SelectItem value="IELTS">IELTS</SelectItem>
            </SelectContent>
          </Select>
          <div />
          {(['listening', 'reading', 'speaking', 'writing'] as const).map(band => (
            <input
              key={band}
              type="number"
              placeholder={band.charAt(0).toUpperCase()}
              className="h-8 rounded border border-input bg-background px-2 text-xs"
              value={pd.englishTest?.[band] ?? ''}
              onChange={e => patchEnglish({ [band]: Number(e.target.value) })}
            />
          ))}
        </div>
      </div>

      <div>
        <Label className="text-xs text-muted-foreground">
          Partner has positive skills assessment?
        </Label>
        <div className="grid grid-cols-2 gap-2 mt-1">
          {[true, false].map(v => (
            <button
              key={String(v)}
              type="button"
              onClick={() => patchPartner({ hasSkillsAssessment: v })}
              className={`h-8 rounded border text-xs transition-colors ${
                pd.hasSkillsAssessment === v
                  ? 'border-indigo-500 bg-indigo-500/15 text-indigo-300'
                  : 'border-input text-muted-foreground'
              }`}
            >
              {v ? 'Yes (+5)' : 'No'}
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
