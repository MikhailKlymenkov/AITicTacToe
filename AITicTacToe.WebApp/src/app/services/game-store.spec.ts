import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FakeGameHub, provideFakeGameHub } from '../../testing/fake-game-hub';
import { makeGame } from '../../testing/make-game';
import { GameStore } from './game-store';

/** The state the Backend pushes when the AI could not answer the human's first move. */
const aborted = (version: number) =>
  makeGame({ version, moveCount: 1, currentPlayer: 'O', status: 'Aborted', aiFailure: 'NoMove' });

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

  it('keeps an aborted game pushed before the response to the human move arrives', async () => {
    const move = store.play(0, 0);
    // The AI fails instantly: its push (version 2) overtakes the HTTP response (version 1).
    hub.push(aborted(2));
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, moveCount: 1, currentPlayer: 'O' }));
    await move;

    expect(store.game()?.status).toBe('Aborted');
    expect(store.game()?.aiFailure).toBe('NoMove');
  });

  it('reports the AI as thinking on its turn until it fails', () => {
    expect(store.aiThinking()).toBe(false);

    hub.push(makeGame({ version: 1, moveCount: 1, currentPlayer: 'O' }));
    expect(store.aiThinking()).toBe(true);

    hub.push(aborted(2));
    expect(store.aiThinking()).toBe(false);
  });

  it('marks the game expired when the server says so, keeping its last state', () => {
    hub.expire('game-1');

    expect(store.expired()).toBe(true);
    expect(store.gameInProgress()).toBe(false);
    expect(store.canPlay()).toBe(false);
    expect(store.game()?.id).toBe('game-1');
  });

  it('ignores the expiry of another game', () => {
    hub.expire('game-0');

    expect(store.expired()).toBe(false);
  });

  it('ignores states of an expired game that arrive late', () => {
    hub.expire('game-1');
    hub.push(makeGame({ version: 1, moveCount: 1 }));

    expect(store.game()?.version).toBe(0);
  });

  it('marks the game expired when a move finds it gone', async () => {
    const move = store.play(0, 0);
    http
      .expectOne('/api/games/game-1/moves')
      .flush({ title: 'Not Found' }, { status: 404, statusText: 'Not Found' });
    await move;

    expect(store.expired()).toBe(true);
    expect(store.error()).toBeNull();
  });

  it('marks the game expired when it is gone on resubscribing', async () => {
    hub.snapshot = null;

    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame({ id: 'game-2' }));
    await started;

    expect(store.expired()).toBe(true);
  });

  it('starts fresh after an expired game', async () => {
    hub.expire('game-1');

    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame({ id: 'game-2' }));
    await started;

    expect(store.expired()).toBe(false);
    expect(store.canPlay()).toBe(true);
  });

  it('ends the game when the AI fails', () => {
    expect(store.gameInProgress()).toBe(true);

    hub.push(aborted(1));

    expect(store.gameInProgress()).toBe(false);
    expect(store.canPlay()).toBe(false);
  });
});
