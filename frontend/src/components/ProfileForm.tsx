import { Label } from '@/components/ui/label';
import {
  Select, SelectContent, SelectItem,
  SelectTrigger, SelectValue,
} from '@/components/ui/select';
import { useState } from 'react';
import { searchOccupations } from '../lib/api';
import type {
  AustralianWorkYears, EducationLevel, EoiProfile,
  OccupationResult, OverseasWorkYears, PartnerStatus,
} from '../types/eoi';
import { NumberInput } from './NumberInput';
import { PartnerFields } from './PartnerFields';

interface Props {
  profile: EoiProfile;
  onChange: (patch: Partial<EoiProfile>) => void;
}

const AU_STATES = ['ACT', 'NSW', 'NT', 'QLD', 'SA', 'TAS', 'VIC', 'WA'];

export function ProfileForm({ profile, onChange }: Props) {
  const [occupationQuery, setOccupationQuery] = useState('');
  const [suggestions, setSuggestions] = useState<OccupationResult[]>([]);

  const handleOccupationSearch = async (q: string) => {
    setOccupationQuery(q);
    if (q.length >= 2) setSuggestions(await searchOccupations(q));
    else setSuggestions([]);
  };

  return (
    <div className="space-y-4 p-5 overflow-y-auto">
      <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
        Your Profile
      </p>

      {/* Age */}
      <div>
        <Label className="text-xs text-muted-foreground">Age</Label>
        <NumberInput
          className="mt-1 h-9 w-full rounded border border-input bg-background px-3 text-sm"
          value={profile.age}
          min={0}
          max={99}
          onChange={v => onChange({ age: v })}
        />
      </div>

      {/* Occupation */}
      <div className="relative">
        <Label className="text-xs text-muted-foreground">Occupation (ANZSCO)</Label>
        <input
          type="text"
          className="mt-1 h-9 w-full rounded border border-input bg-background px-3 text-sm"
          placeholder="e.g. Software Engineer or 261313"
          value={occupationQuery || profile.anzscoCode}
          onChange={e => handleOccupationSearch(e.target.value)}
        />
        {suggestions.length > 0 && (
          <div className="absolute z-10 mt-1 w-full rounded border border-input bg-popover shadow-lg">
            {suggestions.map(o => (
              <button
                key={o.code}
                type="button"
                className="w-full px-3 py-2 text-left text-xs hover:bg-accent"
                onClick={() => {
                  onChange({ anzscoCode: o.code });
                  setOccupationQuery(`${o.code} — ${o.title}`);
                  setSuggestions([]);
                }}
              >
                <span className="font-mono text-muted-foreground">{o.code}</span>{' '}
                {o.title}
              </button>
            ))}
          </div>
        )}
      </div>

      {/* English */}
      <div>
        <Label className="text-xs text-muted-foreground">English Test</Label>
        <div className="mt-1 grid grid-cols-2 gap-2">
          <Select
            value={profile.english.testType}
            onValueChange={v => onChange({ english: { ...profile.english, testType: v as 'PTE' | 'IELTS' } })}
          >
            <SelectTrigger className="h-8 text-xs"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="PTE">PTE</SelectItem>
              <SelectItem value="IELTS">IELTS</SelectItem>
            </SelectContent>
          </Select>
          <div />
          {(['listening', 'reading', 'speaking', 'writing'] as const).map(band => (
            <NumberInput
              key={band}
              placeholder={band.charAt(0).toUpperCase() + band.slice(1)}
              className="h-8 rounded border border-input bg-background px-2 text-xs"
              value={profile.english[band]}
              min={0}
              max={90}
              onChange={v => onChange({ english: { ...profile.english, [band]: v } })}
            />
          ))}
        </div>
      </div>

      {/* Education */}
      <div>
        <Label className="text-xs text-muted-foreground">Highest Qualification</Label>
        <Select
          value={profile.education}
          onValueChange={v => onChange({ education: v as EducationLevel })}
        >
          <SelectTrigger className="mt-1 h-9 text-xs"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="Doctorate">PhD / Doctorate (20 pts)</SelectItem>
            <SelectItem value="BachelorOrHigher">Bachelor / Master / Diploma ≥2yr (15 pts)</SelectItem>
            <SelectItem value="DiplomaOrTrade">Diploma / Trade ≥1yr (10 pts)</SelectItem>
            <SelectItem value="None">None (0 pts)</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Specialist Education */}
      <ToggleField
        label="AU Masters by research or PhD in STEM/ICT?"
        hint="+10 pts if yes"
        value={profile.hasSpecialistEducation}
        onChange={v => onChange({ hasSpecialistEducation: v })}
      />

      {/* Australian Study */}
      <ToggleField
        label="Studied ≥ 2 years in Australia?"
        hint="+5 pts"
        value={profile.australianStudy}
        onChange={v => onChange({ australianStudy: v })}
      />

      {/* Professional Year */}
      <ToggleField
        label="Completed Professional Year in AU?"
        hint="+5 pts"
        value={profile.professionalYear}
        onChange={v => onChange({ professionalYear: v })}
      />

      {/* NAATI */}
      <ToggleField
        label="NAATI CCL accreditation?"
        hint="+5 pts"
        value={profile.naatiCcl}
        onChange={v => onChange({ naatiCcl: v })}
      />

      {/* Overseas Work */}
      <div>
        <Label className="text-xs text-muted-foreground">Overseas skilled work exp (last 10 yrs)</Label>
        <Select
          value={profile.overseasWork}
          onValueChange={v => onChange({ overseasWork: v as OverseasWorkYears })}
        >
          <SelectTrigger className="mt-1 h-9 text-xs"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="None">None (0 pts)</SelectItem>
            <SelectItem value="LessThanThree">Less than 3 years (0 pts)</SelectItem>
            <SelectItem value="ThreeToFour">3–4 years (5 pts)</SelectItem>
            <SelectItem value="FiveToSeven">5–7 years (10 pts)</SelectItem>
            <SelectItem value="EightPlus">8+ years (15 pts)</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Australian Work */}
      <div>
        <Label className="text-xs text-muted-foreground">Australian skilled work exp (last 10 yrs)</Label>
        <Select
          value={profile.australianWork}
          onValueChange={v => onChange({ australianWork: v as AustralianWorkYears })}
        >
          <SelectTrigger className="mt-1 h-9 text-xs"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="None">None / less than 1 year (0 pts)</SelectItem>
            <SelectItem value="LessThanOne">Less than 1 year (0 pts)</SelectItem>
            <SelectItem value="OneToTwo">1–2 years (5 pts)</SelectItem>
            <SelectItem value="ThreeToFour">3–4 years (10 pts)</SelectItem>
            <SelectItem value="FiveToSeven">5–7 years (15 pts)</SelectItem>
            <SelectItem value="EightPlus">8+ years (20 pts)</SelectItem>
          </SelectContent>
        </Select>
        <p className="mt-1 text-xs text-amber-600">⚠ Overseas + Australian combined max = 20 pts</p>
      </div>

      {/* Partner */}
      <div>
        <Label className="text-xs text-muted-foreground">Partner / Marital Status</Label>
        <div className="mt-1 grid grid-cols-3 gap-2">
          {([
            ['Single', 'Single', '+10'],
            ['HasPartner', 'Has partner', '0–10'],
            ['PartnerIsAuNzPrCitizen', 'Partner AU/NZ PR', '+10'],
          ] as [PartnerStatus, string, string][]).map(([val, label, pts]) => (
            <button
              key={val}
              type="button"
              onClick={() => onChange({ partnerStatus: val, partnerDetails: val === 'HasPartner' ? profile.partnerDetails : null })}
              className={`rounded border py-2 text-xs transition-colors ${
                profile.partnerStatus === val
                  ? 'border-indigo-500 bg-indigo-50 text-indigo-700'
                  : 'border-input text-muted-foreground'
              }`}
            >
              <div>{label}</div>
              <div className="text-green-600">{pts}</div>
            </button>
          ))}
        </div>
      </div>

      {profile.partnerStatus === 'HasPartner' && (
        <PartnerFields profile={profile} onChange={onChange} />
      )}

      {/* Target State */}
      <div>
        <Label className="text-xs text-muted-foreground">Target state (190/491)</Label>
        <Select
          value={profile.targetState ?? ''}
          onValueChange={v => onChange({ targetState: v === 'none' ? null : v })}
        >
          <SelectTrigger className="mt-1 h-9 text-xs"><SelectValue placeholder="Select state…" /></SelectTrigger>
          <SelectContent>
            <SelectItem value="none">None (189 only)</SelectItem>
            {AU_STATES.map(s => <SelectItem key={s} value={s}>{s}</SelectItem>)}
          </SelectContent>
        </Select>
        <p className="mt-1 text-xs text-muted-foreground">190: +5 pts · 491: +15 pts (for pool comparison)</p>
      </div>
    </div>
  );
}

function ToggleField({
  label, hint, value, onChange,
}: { label: string; hint: string; value: boolean; onChange: (v: boolean) => void }) {
  return (
    <div>
      <Label className="text-xs text-muted-foreground">{label}</Label>
      <div className="mt-1 grid grid-cols-2 gap-2">
        {[true, false].map(v => (
          <button
            key={String(v)}
            type="button"
            onClick={() => onChange(v)}
            className={`h-8 rounded border text-xs transition-colors ${
              value === v
                ? 'border-indigo-500 bg-indigo-50 text-indigo-700'
                : 'border-input text-muted-foreground'
            }`}
          >
            {v ? `Yes (${hint})` : 'No'}
          </button>
        ))}
      </div>
    </div>
  );
}
