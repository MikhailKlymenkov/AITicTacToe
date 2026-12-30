import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateGameRequest, Game, MakeMoveRequest, RestartGameRequest } from '../models/game.models';
import { environment } from '../../environments/environment';

/** Base URL of the Backend API: the Backend's address in production; proxied in development (see proxy.conf.json). */
export const API_BASE_URL = `${environment.backendUrl}/api`;

@Injectable({ providedIn: 'root' })
export class GameApi {
  private readonly http = inject(HttpClient);

  createGame(request: CreateGameRequest): Observable<Game> {
    return this.http.post<Game>(`${API_BASE_URL}/games`, request);
  }

  /** Starts the game over, keeping its id. Fails with 404 if the Backend no longer has the game. */
  restartGame(gameId: string, request: RestartGameRequest): Observable<Game> {
    return this.http.post<Game>(`${API_BASE_URL}/games/${gameId}/restart`, request);
  }

  makeMove(gameId: string, request: MakeMoveRequest): Observable<Game> {
    return this.http.post<Game>(`${API_BASE_URL}/games/${gameId}/moves`, request);
  }
}
