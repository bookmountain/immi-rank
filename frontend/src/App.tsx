import { useEffect, useState } from 'react';
import { ProfileForm } from './components/ProfileForm';
import { ScrapeControls } from './components/ScrapeControls';
import { ScorePanel } from './components/ScorePanel';
import { useEoiScore } from './hooks/useEoiScore';
import { DEFAULT_PROFILE, type EoiProfile } from './types/eoi';

const STORAGE_KEY = 'immirank-profile';

function loadProfile(): EoiProfile {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return DEFAULT_PROFILE;
    return { ...DEFAULT_PROFILE, ...JSON.parse(raw) };
  } catch {
    return DEFAULT_PROFILE;
  }
}

export default function App() {
  const [profile, setProfile] = useState<EoiProfile>(loadProfile);
  const { scoreResult, connected } = useEoiScore(profile);

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(profile));
  }, [profile]);

  const onChange = (patch: Partial<EoiProfile>) =>
    setProfile(prev => ({ ...prev, ...patch }));

  return (
    <div className="min-h-screen bg-background text-foreground">
      {/* Header */}
      <header className="border-b border-border px-4 py-3 flex flex-wrap items-center justify-between gap-3 sm:px-6">
        <div>
          <h1 className="text-lg font-bold tracking-tight">ImmiRank</h1>
          <p className="text-xs text-muted-foreground">SkillSelect EOI Calculator</p>
        </div>
        <div className="flex flex-wrap items-center justify-end gap-3">
          <ScrapeControls />
          <div className={`text-xs px-2 py-1 rounded-full border ${
            connected
              ? 'border-green-600/40 bg-green-50 text-green-700'
              : 'border-muted text-muted-foreground'
          }`}>
            {connected ? '● Live' : '○ Connecting...'}
          </div>
        </div>
      </header>

      {/* Two-panel layout */}
      <div className="flex h-[calc(100vh-53px)]">
        {/* Left: Profile Form */}
        <aside className="w-[420px] flex-shrink-0 border-r border-border overflow-y-auto">
          <ProfileForm profile={profile} onChange={onChange} />
        </aside>

        {/* Right: Results */}
        <main className="flex-1 overflow-y-auto">
          <ScorePanel profile={profile} scoreResult={scoreResult} />
        </main>
      </div>
    </div>
  );
}
