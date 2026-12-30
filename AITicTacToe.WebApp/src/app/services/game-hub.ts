import { Injectable } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { Game } from '../models/game.models';
import { environment } from '../../environments/environment';

/** SignalR hub of the Backend (AITicTacToe.Api/Hubs/GameHub.cs); addressed like {@link API_BASE_URL}. */
export const GAME_HUB_URL = `${environment.backendUrl}/hubs/game`;

/** Push channel for game changes the client did not request itself, such as AI moves. */
@Injectable({ providedIn: 'root' })
export class GameHub {
  private readonly connection: HubConnection = new HubConnectionBuilder()
    .withUrl(GAME_HUB_URL)
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();

  private starting: Promise<void> | null = null;

  onGameUpdated(handler: (game: Game) => void): void {
    this.connection.on('GameUpdated', handler);
  }

  /** The Backend removed a game after a long time without a move. */
  onGameExpired(handler: (gameId: string) => void): void {
    this.connection.on('GameExpired', handler);
  }

  /** Called after an automatic reconnect. Subscriptions are lost on reconnect and must be renewed. */
  onReconnected(handler: () => void): void {
    this.connection.onreconnected(() => handler());
  }

  /** Subscribes to a game's updates and returns its current state (`null` if the game no longer exists). */
  async join(gameId: string): Promise<Game | null> {
    await this.ensureConnected();
    return this.connection.invoke<Game | null>('JoinGame', gameId);
  }

  async leave(gameId: string): Promise<void> {
    if (this.connection.state === HubConnectionState.Connected) {
      await this.connection.invoke('LeaveGame', gameId);
    }
  }

  private async ensureConnected(): Promise<void> {
    if (this.connection.state === HubConnectionState.Disconnected) {
      this.starting ??= this.connection.start().finally(() => (this.starting = null));
    }
    await this.starting;
  }
}
