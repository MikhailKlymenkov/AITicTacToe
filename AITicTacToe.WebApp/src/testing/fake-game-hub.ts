import { Game } from '../app/models/game.models';
import { GameHub } from '../app/services/game-hub';
import { makeGame } from './make-game';

/** Test double for {@link GameHub}: no network; `push` simulates a server message. */
export class FakeGameHub implements Pick<
  GameHub,
  'onGameUpdated' | 'onGameExpired' | 'onReconnected' | 'join' | 'leave'
> {
  private gameUpdated?: (game: Game) => void;
  private gameExpired?: (gameId: string) => void;
  private reconnected?: () => void;

  /**
   * What `join` resolves to; `null` means the game no longer exists. By default the game exists and nothing
   * happened since it was created (a state older than any real one, so the store keeps what it has).
   */
  snapshot: Game | null | undefined;

  onGameUpdated(handler: (game: Game) => void): void {
    this.gameUpdated = handler;
  }

  onGameExpired(handler: (gameId: string) => void): void {
    this.gameExpired = handler;
  }

  onReconnected(handler: () => void): void {
    this.reconnected = handler;
  }

  async join(gameId: string): Promise<Game | null> {
    return this.snapshot === undefined ? makeGame({ id: gameId, version: -1 }) : this.snapshot;
  }

  async leave(): Promise<void> {}

  push(game: Game): void {
    this.gameUpdated?.(game);
  }

  expire(gameId: string): void {
    this.gameExpired?.(gameId);
  }

  /** Simulates an automatic reconnect of the connection. */
  reconnect(): void {
    this.reconnected?.();
  }
}

export const provideFakeGameHub = (hub = new FakeGameHub()) => ({ provide: GameHub, useValue: hub });
