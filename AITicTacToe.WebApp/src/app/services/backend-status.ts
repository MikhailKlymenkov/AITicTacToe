import { HttpClient } from '@angular/common/http';
import { Injectable, InjectionToken, inject, signal } from '@angular/core';
import { firstValueFrom, timeout } from 'rxjs';
import { API_BASE_URL } from './game-api';

/** Endpoint that answers once the Backend, including the AI, is ready (AITicTacToe.Api, `MapHealthChecks`). */
export const HEALTH_URL = `${API_BASE_URL}/health`;

export type BackendState = 'checking' | 'ready' | 'unreachable';

/** How long to wait for the Backend, in milliseconds. */
export interface BackendWaitTimes {
  /** One health request; a slower one is abandoned and sent again. */
  attempt: number;
  /** Pause between a failed request and the next. */
  retryDelay: number;
  /** Total wait before giving up and offering to try again. */
  giveUpAfter: number;
}

/**
 * The Backend may need a while to answer the first request after it has been idle, because it loads the AI model
 * before serving anything, so the wait is generous.
 */
export const BACKEND_WAIT_TIMES = new InjectionToken<BackendWaitTimes>('BACKEND_WAIT_TIMES', {
  providedIn: 'root',
  factory: () => ({ attempt: 30_000, retryDelay: 2_000, giveUpAfter: 180_000 }),
});

/**
 * Whether the Backend can be used yet. Starts checking as soon as it is first injected (when the start screen
 * opens), so the Backend gets ready while the player is still choosing who moves first.
 */
@Injectable({ providedIn: 'root' })
export class BackendStatus {
  private readonly http = inject(HttpClient);
  private readonly waitTimes = inject(BACKEND_WAIT_TIMES);

  private readonly stateSignal = signal<BackendState>('checking');
  readonly state = this.stateSignal.asReadonly();

  private checking: Promise<void> | null = null;

  constructor() {
    void this.check();
  }

  /** Asks the Backend until it answers or the wait times run out. Does nothing once it is ready or while checking. */
  check(): Promise<void> {
    if (this.stateSignal() === 'ready') return Promise.resolve();
    this.checking ??= this.waitForBackend().finally(() => (this.checking = null));
    return this.checking;
  }

  private async waitForBackend(): Promise<void> {
    this.stateSignal.set('checking');
    const deadline = Date.now() + this.waitTimes.giveUpAfter;

    while (true) {
      try {
        await firstValueFrom(
          this.http.get(HEALTH_URL, { responseType: 'text' }).pipe(timeout(this.waitTimes.attempt)),
        );
        this.stateSignal.set('ready');
        return;
      } catch {
        if (Date.now() + this.waitTimes.retryDelay >= deadline) {
          this.stateSignal.set('unreachable');
          return;
        }
        await new Promise((resolve) => setTimeout(resolve, this.waitTimes.retryDelay));
      }
    }
  }
}
