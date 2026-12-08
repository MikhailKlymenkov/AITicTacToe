import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateGameRequest, Game, MakeMoveRequest } from '../models/game.models';

/** Base URL of the Backend API. In development the Angular dev server proxies `/api` (see proxy.conf.json). */
export const API_BASE_URL = '/api';

@Injectable({ providedIn: 'root' })
export class GameApi {
  private readonly http = inject(HttpClient);

  createGame(request: CreateGameRequest): Observable<Game> {
    return this.http.post<Game>(`${API_BASE_URL}/games`, request);
  }

  makeMove(gameId: string, request: MakeMoveRequest): Observable<Game> {
    return this.http.post<Game>(`${API_BASE_URL}/games/${gameId}/moves`, request);
  }
}
