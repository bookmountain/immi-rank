import { useState } from 'react';
import { ProfileForm } from './components/ProfileForm';
import { ScorePanel } from './components/ScorePanel';
import { useEoiScore } from './hooks/useEoiScore';
import { DEFAULT_PROFILE, type EoiProfile } from './types/eoi';

export default function App() {
  const [profile, setProfile] = useState<EoiProfile>(DEFAULT_PROFILE);
  const { scoreResult, connected } = useEoiScore(profile);

  const onChange = (patch: Partial<EoiProfile>) =>
    setProfile(prev => ({ ...prev, ...patch }));

  return (
    <div className="min-h-screen bg-background text-foreground">
      {/* Header */}
      <header className="border-b border-border px-6 py-3 flex items-center justify-between">
        <div>
          <h1 className="text-lg font-bold tracking-tight">ImmiRank</h1>
          <p className="text-xs text-muted-foreground">SkillSelect EOI Calculator</p>
        </div>
        <div className={`text-xs px-2 py-1 rounded-full border ${
          connected
            ? 'border-green-500/40 bg-green-500/10 text-green-400'
            : 'border-muted text-muted-foreground'
        }`}>
          {connected ? '● Live' : '○ Connecting...'}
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
