import * as signalR from '@microsoft/signalr';
import { useCallback, useEffect, useRef, useState } from 'react';
import type { EoiProfile, EoiScoreResult } from '../types/eoi';

const HUB_URL = 'http://localhost:5001/hubs/eoi-score';

export function useEoiScore(profile: EoiProfile) {
  const [scoreResult, setScoreResult] = useState<EoiScoreResult | null>(null);
  const [connected, setConnected] = useState(false);
  const connectionRef = useRef<signalR.HubConnection | null>(null);
  const startingRef = useRef(false);

  useEffect(() => {
    // Reuse existing connection on Strict Mode remount
    if (connectionRef.current) {
      if (connectionRef.current.state === signalR.HubConnectionState.Connected) {
        setConnected(true);
      }
      return;
    }

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000])
      .build();

    connection.on('ScoreUpdated', (result: EoiScoreResult) => {
      setScoreResult(result);
    });

    connection.onreconnecting(() => setConnected(false));
    connection.onreconnected(() => setConnected(true));
    connection.onclose(() => setConnected(false));

    connectionRef.current = connection;

    const startConnection = async () => {
      if (startingRef.current) return;
      if (connection.state !== signalR.HubConnectionState.Disconnected) return;
      startingRef.current = true;
      try {
        await connection.start();
        setConnected(true);
      } catch (err) {
        console.warn('SignalR connection failed, retrying in 3s:', err);
        setTimeout(startConnection, 3000);
      } finally {
        startingRef.current = false;
      }
    };

    startConnection();
  }, []);

  const recalculate = useCallback(() => {
    if (connectionRef.current?.state === signalR.HubConnectionState.Connected) {
      connectionRef.current.invoke('RecalculateScore', profile);
    }
  }, [profile]);

  useEffect(() => {
    if (connected) recalculate();
  }, [connected, recalculate]);

  return { scoreResult, connected };
}
