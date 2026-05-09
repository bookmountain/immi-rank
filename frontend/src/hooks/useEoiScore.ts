import * as signalR from '@microsoft/signalr';
import { useCallback, useEffect, useRef, useState } from 'react';
import type { EoiProfile, EoiScoreResult } from '../types/eoi';

const HUB_URL = 'http://localhost:5000/hubs/eoi-score';

export function useEoiScore(profile: EoiProfile) {
  const [scoreResult, setScoreResult] = useState<EoiScoreResult | null>(null);
  const [connected, setConnected] = useState(false);
  const connectionRef = useRef<signalR.HubConnection | null>(null);

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect()
      .build();

    connection.on('ScoreUpdated', (result: EoiScoreResult) => {
      setScoreResult(result);
    });

    connection.start()
      .then(() => setConnected(true))
      .catch(err => console.error('SignalR connection error:', err));

    connectionRef.current = connection;

    return () => {
      connection.stop();
    };
  }, []);

  const recalculate = useCallback(() => {
    if (connectionRef.current?.state === signalR.HubConnectionState.Connected) {
      connectionRef.current.invoke('RecalculateScore', profile);
    }
  }, [profile]);

  // Recalculate whenever profile changes
  useEffect(() => {
    if (connected) recalculate();
  }, [connected, recalculate]);

  return { scoreResult, connected };
}
