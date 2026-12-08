import { Game } from '../app/models/game.models';
import { GameHub } from '../app/services/game-hub';

/** Test double for {@link GameHub}: no network; `push` simulates a server message. */
export class FakeGameHub implements Pick<GameHub, 'onGameUpdated' | 'onReconnected' | 'join' | 'leave'> {
  private gameUpdated?: (game: Game) => void;

  /** What `join` resolves to. */
  snapshot: Game | null = null;

  onGameUpdated(handler: (game: Game) => void): void {
    this.gameUpdated = handler;
  }

  onReconnected(): void {}

  async join(): Promise<Game | null> {
    return this.snapshot;
  }

  async leave(): Promise<void> {}

  push(game: Game): void {
    this.gameUpdated?.(game);
  }
}

export const provideFakeGameHub = (hub = new FakeGameHub()) => ({ provide: GameHub, useValue: hub });
