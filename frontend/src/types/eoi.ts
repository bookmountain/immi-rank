export type EnglishTestType = 'PTE' | 'IELTS';
export type EducationLevel = 'none' | 'diploma_trade' | 'bachelor_or_higher' | 'doctorate';
export type OverseasWorkYears = 'none' | 'less_than_3' | '3_to_4' | '5_to_7' | '8_plus';
export type AustralianWorkYears = 'none' | 'less_than_1' | '1_to_2' | '3_to_4' | '5_to_7' | '8_plus';
export type PartnerStatus = 'single' | 'has_partner' | 'partner_is_au_nz_pr_citizen';

export interface EnglishTestInput {
  testType: EnglishTestType;
  listening: number;
  reading: number;
  speaking: number;
  writing: number;
}

export interface PartnerDetails {
  englishTest: EnglishTestInput | null;
  hasSkillsAssessment: boolean;
}

export interface EoiProfile {
  age: number;
  anzscoCode: string;
  english: EnglishTestInput;
  education: EducationLevel;
  hasSpecialistEducation: boolean;
  australianStudy: boolean;
  professionalYear: boolean;
  naatiCcl: boolean;
  overseasWork: OverseasWorkYears;
  australianWork: AustralianWorkYears;
  partnerStatus: PartnerStatus;
  partnerDetails: PartnerDetails | null;
  targetState: string | null;
}

export interface EoiScoreBreakdown {
  age: number;
  english: number;
  education: number;
  specialistEducation: number;
  australianStudy: number;
  professionalYear: number;
  naatiCcl: number;
  workExperience: number;
  partner: number;
}

export interface EoiScoreResult {
  totalScore: number;
  breakdown: EoiScoreBreakdown;
  ageWarning: string | null;
}

export interface ScoreBandData {
  scoreBand: number;
  eoiCount: number;
}

export interface PoolRankResult {
  eoisAbove: number;
  eoisAtBand: number;
  eoisBelow: number;
  totalPool: number;
  percentileFromTop: number;
  lastCutoffScore: number | null;
  lastInvitationsIssued: number | null;
  lastRoundDate: string | null;
  wouldHaveBeenInvited: boolean;
  bands: ScoreBandData[];
}

export interface OccupationResult {
  code: string;
  title: string;
  onMltssl: boolean;
  onStsol: boolean;
}

export const DEFAULT_PROFILE: EoiProfile = {
  age: 28,
  anzscoCode: '',
  english: { testType: 'PTE', listening: 0, reading: 0, speaking: 0, writing: 0 },
  education: 'bachelor_or_higher',
  hasSpecialistEducation: false,
  australianStudy: false,
  professionalYear: false,
  naatiCcl: false,
  overseasWork: 'none',
  australianWork: 'none',
  partnerStatus: 'single',
  partnerDetails: null,
  targetState: null,
};
