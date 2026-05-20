export function extractAnzscoCode(value: string): string | null {
  return value.match(/\b\d{6}\b/)?.[0] ?? null;
}
