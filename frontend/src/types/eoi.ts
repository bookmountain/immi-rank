export type EnglishTestType = 'PTE' | 'IELTS';
export type EducationLevel = 'None' | 'DiplomaOrTrade' | 'BachelorOrHigher' | 'Doctorate';
export type OverseasWorkYears = 'None' | 'LessThanThree' | 'ThreeToFour' | 'FiveToSeven' | 'EightPlus';
export type AustralianWorkYears = 'None' | 'LessThanOne' | 'OneToTwo' | 'ThreeToFour' | 'FiveToSeven' | 'EightPlus';
export type PartnerStatus = 'Single' | 'HasPartner' | 'PartnerIsAuNzPrCitizen';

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
  education: 'BachelorOrHigher',
  hasSpecialistEducation: false,
  australianStudy: false,
  professionalYear: false,
  naatiCcl: false,
  overseasWork: 'None',
  australianWork: 'None',
  partnerStatus: 'Single',
  partnerDetails: null,
  targetState: null,
};
