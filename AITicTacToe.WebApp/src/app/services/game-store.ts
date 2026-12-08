import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BOARD_SIZE, Cell, Game, Player, PlayerKind } from '../models/game.models';
import { GameApi } from './game-api';
import { GameHub } from './game-hub';

export type ConnectionState = 'connecting' | 'online' | 'offline';

/**
 * Application state for the game screen. Components read signals; user actions go through methods.
 * The human's moves go over HTTP; the AI's moves arrive over the {@link GameHub} push channel.
 */
@Injectable({ providedIn: 'root' })
export class GameStore {
  private readonly api = inject(GameApi);
  private readonly hub = inject(GameHub);

  constructor() {
    this.hub.onGameUpdated((game) => this.apply(game));
    this.hub.onGameExpired((gameId) => this.expiredGameId.set(gameId));
    this.hub.onReconnected(() => {
      const game = this.game();
      if (game) void this.subscribe(game.id).catch((error) => this.fail(error));
    });
  }

  readonly game = signal<Game | null>(null);
  readonly connection = signal<ConnectionState>('connecting');
  readonly error = signal<string | null>(null);

  /** True while a request is in flight. Blocks input but is deliberately not shown, to avoid flicker. */
  private busy = false;

  /** Who moves first in the next game; that player plays X. */
  readonly firstPlayer = signal<PlayerKind>('Ai');

  /** The board to render; an empty one while there is no game (e.g. Backend unreachable). */
  readonly cells = computed<Cell[][]>(
    () => this.game()?.cells ?? Array.from({ length: BOARD_SIZE }, () => Array<Cell>(BOARD_SIZE).fill(null)),
  );

  readonly currentPlayer = computed<Player | undefined>(() => {
    const game = this.game();
    return game?.players.find((p) => p.symbol === game.currentPlayer);
  });

  /** The id of a game the Backend no longer has (expired for inactivity, or lost in a server restart). */
  private readonly expiredGameId = signal<string | null>(null);

  /** Whether the shown game no longer exists on the Backend. Its last state stays visible, but it cannot be played. */
  readonly expired = computed(() => {
    const game = this.game();
    return !!game && game.id === this.expiredGameId();
  });

  /** Whether the game can still be played, so starting a new one would throw it away. */
  readonly gameInProgress = computed(() => this.game()?.status === 'InProgress' && !this.expired());

  /** Whether the board accepts the human's move. */
  readonly canPlay = computed(
    () => this.gameInProgress() && this.currentPlayer()?.kind === 'Human' && this.connection() === 'online',
  );

  /** Whether the AI is working on its move. A failed AI turn aborts the game, which ends this. */
  readonly aiThinking = computed(
    () => this.gameInProgress() && this.currentPlayer()?.kind === 'Ai' && this.connection() === 'online',
  );

  async init(): Promise<void> {
    this.connection.set('connecting');
    await this.newGame();
  }

  async newGame(): Promise<void> {
    await this.run(async () => {
      const previous = this.game();
      const game = await firstValueFrom(this.api.createGame({ firstPlayer: this.firstPlayer() }));
      this.game.set(game);
      if (previous) void this.hub.leave(previous.id).catch(() => {});
      await this.subscribe(game.id);
    });
  }

  async play(row: number, column: number): Promise<void> {
    const game = this.game();
    if (!game || !this.canPlay()) return;

    await this.run(async () => {
      try {
        this.apply(await firstValueFrom(this.api.makeMove(game.id, { row, column })));
      } catch (error) {
        if (!(error instanceof HttpErrorResponse && error.status === 404)) throw error;
        this.expiredGameId.set(game.id);
      }
    });
  }

  /**
   * Subscribes to pushes for the game and catches up with anything that happened before (e.g. the AI's first move).
   * Finds out here if the game expired while this client was offline.
   */
  private async subscribe(gameId: string): Promise<void> {
    const snapshot = await this.hub.join(gameId);
    if (snapshot) this.apply(snapshot);
    else this.expiredGameId.set(gameId);
  }

  /**
   * Shows a state of the current game unless it is older than the one shown: an HTTP response
   * and a push can arrive in either order. States of other games (e.g. a previous one) are ignored,
   * and so are late states of an expired game.
   */
  private apply(game: Game): void {
    const current = this.game();
    if (!current || current.id !== game.id || game.version < current.version || this.expired()) return;
    this.game.set(game);
  }

  private async run(action: () => Promise<void>): Promise<void> {
    if (this.busy) return;
    this.busy = true;
    try {
      await action();
      this.error.set(null);
      this.connection.set('online');
    } catch (error) {
      this.fail(error);
    } finally {
      this.busy = false;
    }
  }

  private fail(error: unknown): void {
    if (error instanceof HttpErrorResponse && !isUnreachable(error)) {
      // The Backend answered, so it is reachable; the request itself was rejected.
      this.connection.set('online');
      this.error.set(error.error?.detail ?? error.message);
    } else {
      this.connection.set('offline');
      this.error.set('Connection error: the server is not responding.');
    }
  }
}

/** No response at all (status 0), or a proxy in front of the Backend reporting it down (502/503/504). */
function isUnreachable(error: HttpErrorResponse): boolean {
  return error.status === 0 || (error.status >= 502 && error.status <= 504);
}
