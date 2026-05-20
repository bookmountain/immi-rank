import { ExternalLink, RefreshCw } from 'lucide-react';
import { useState } from 'react';
import { HANGFIRE_DASHBOARD_URL, triggerScrape } from '../lib/api';
import { Button } from './ui/button';

type ScrapeStatus =
  | { type: 'idle' }
  | { type: 'success'; jobId: string }
  | { type: 'error'; message: string };

export function ScrapeControls() {
  const [status, setStatus] = useState<ScrapeStatus>({ type: 'idle' });
  const [isTriggering, setIsTriggering] = useState(false);

  async function onTriggerScrape() {
    setIsTriggering(true);
    setStatus({ type: 'idle' });

    try {
      const result = await triggerScrape();
      setStatus({ type: 'success', jobId: result.jobId });
    } catch {
      setStatus({ type: 'error', message: 'Scrape trigger failed' });
    } finally {
      setIsTriggering(false);
    }
  }

  return (
    <div className="flex flex-wrap items-center justify-end gap-3">
      <div className="min-w-0 max-w-[180px] truncate text-right text-xs text-muted-foreground">
        {status.type === 'success' && <span>Job {status.jobId}</span>}
        {status.type === 'error' && (
          <span className="text-destructive">{status.message}</span>
        )}
      </div>
      <div className="flex items-center gap-2">
        <Button
          type="button"
          size="sm"
          onClick={onTriggerScrape}
          disabled={isTriggering}
        >
          <RefreshCw className={isTriggering ? 'animate-spin' : undefined} />
          {isTriggering ? 'Scraping' : 'Scrape'}
        </Button>
        <Button type="button" size="sm" variant="outline" asChild>
          <a
            href={HANGFIRE_DASHBOARD_URL}
            target="_blank"
            rel="noreferrer"
          >
            <ExternalLink />
            Jobs
          </a>
        </Button>
      </div>
    </div>
  );
}
