import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FakeGameHub, provideFakeGameHub } from '../../testing/fake-game-hub';
import { BOARD_SIZE, Cell, Game } from '../models/game.models';
import { GameStore } from './game-store';

function makeGame(overrides: Partial<Game> = {}): Game {
  return {
    id: 'game-1',
    version: 0,
    status: 'InProgress',
    currentPlayer: 'X',
    moveCount: 0,
    aiFailure: null,
    players: [
      { symbol: 'X', name: 'You', kind: 'Human' },
      { symbol: 'O', name: 'AI', kind: 'Ai' },
    ],
    cells: Array.from({ length: BOARD_SIZE }, () => Array<Cell>(BOARD_SIZE).fill(null)),
    ...overrides,
  };
}

describe('GameStore', () => {
  let store: GameStore;
  let hub: FakeGameHub;
  let http: HttpTestingController;

  beforeEach(async () => {
    hub = new FakeGameHub();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideFakeGameHub(hub)],
    });
    store = TestBed.inject(GameStore);
    http = TestBed.inject(HttpTestingController);

    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame());
    await started;
  });

  it('applies a pushed AI move for the current game', () => {
    hub.push(makeGame({ version: 1, moveCount: 1 }));

    expect(store.game()?.moveCount).toBe(1);
  });

  it('ignores a push that is older than the shown state', () => {
    hub.push(makeGame({ version: 2, moveCount: 2 }));
    hub.push(makeGame({ version: 1, moveCount: 1 }));

    expect(store.game()?.version).toBe(2);
  });

  it('ignores a push for another game', () => {
    hub.push(makeGame({ id: 'game-2', version: 5 }));

    expect(store.game()?.id).toBe('game-1');
    expect(store.game()?.version).toBe(0);
  });

  it('catches up with the snapshot returned when subscribing', async () => {
    hub.snapshot = makeGame({ id: 'game-2', version: 1, moveCount: 1 });

    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame({ id: 'game-2' }));
    await started;

    expect(store.game()?.moveCount).toBe(1);
  });

  it('keeps an AI failure pushed before the response to the human move arrives', async () => {
    const move = store.play(0, 0);
    // The AI fails instantly: its push (version 2) overtakes the HTTP response (version 1).
    hub.push(makeGame({ version: 2, moveCount: 1, currentPlayer: 'O', aiFailure: 'NoMove' }));
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, moveCount: 1, currentPlayer: 'O' }));
    await move;

    expect(store.game()?.aiFailure).toBe('NoMove');
  });

  it('retries a failed AI turn through the hub', async () => {
    hub.push(makeGame({ version: 1, moveCount: 1, currentPlayer: 'O', aiFailure: 'Error' }));

    await store.retryAiMove();

    expect(hub.aiMoveRequests).toEqual(['game-1']);
  });

  it('does not request an AI move when nothing failed', async () => {
    await store.retryAiMove();

    expect(hub.aiMoveRequests).toEqual([]);
  });

  it('reports the AI as thinking on its turn until it fails', () => {
    expect(store.aiThinking()).toBe(false);

    hub.push(makeGame({ version: 1, moveCount: 1, currentPlayer: 'O' }));
    expect(store.aiThinking()).toBe(true);

    hub.push(makeGame({ version: 2, moveCount: 1, currentPlayer: 'O', aiFailure: 'NoMove' }));
    expect(store.aiThinking()).toBe(false);
  });
});
