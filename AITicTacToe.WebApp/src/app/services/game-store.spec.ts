import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FakeGameHub, provideFakeGameHub } from '../../testing/fake-game-hub';
import { cellsWithMarks, makeGame, markCount } from '../../testing/make-game';
import { Game } from '../models/game.models';
import { AI_MIN_THINKING_TIME, GameStore } from './game-store';

/** The state the Backend pushes when the AI could not answer the human's first move. */
const aborted = (version: number) =>
  makeGame({ version, cells: cellsWithMarks(1), currentPlayer: 'O', status: 'Aborted', aiFailure: 'NoMove' });

/** Lets pending promise continuations run. */
const tick = () => new Promise<void>((resolve) => setTimeout(resolve));

function setup(minThinkingTime: number) {
  const hub = new FakeGameHub();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideFakeGameHub(hub),
      { provide: AI_MIN_THINKING_TIME, useValue: minThinkingTime },
    ],
  });
  return { store: TestBed.inject(GameStore), hub, http: TestBed.inject(HttpTestingController) };
}

describe('GameStore', () => {
  let store: GameStore;
  let hub: FakeGameHub;
  let http: HttpTestingController;

  beforeEach(async () => {
    // The minimum AI thinking time has its own tests below.
    ({ store, hub, http } = setup(0));

    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame());
    await started;
  });

  it('applies a pushed AI move for the current game', () => {
    hub.push(makeGame({ version: 1, cells: cellsWithMarks(1) }));

    expect(markCount(store.game())).toBe(1);
  });

  it('ignores a push that is older than the shown state', () => {
    hub.push(makeGame({ version: 2, cells: cellsWithMarks(2) }));
    hub.push(makeGame({ version: 1, cells: cellsWithMarks(1) }));

    expect(store.game()?.version).toBe(2);
  });

  it('ignores a push for another game', () => {
    hub.push(makeGame({ id: 'game-2', version: 5 }));

    expect(store.game()?.id).toBe('game-1');
    expect(store.game()?.version).toBe(0);
  });

  it('starts a new round by restarting the current game', async () => {
    store.firstPlayer.set('Human');

    const started = store.newGame();
    const request = http.expectOne('/api/games/game-1/restart');
    request.flush(makeGame({ version: 7 }));
    await started;

    expect(request.request.body).toEqual({ firstPlayer: 'Human' });
    expect(store.game()?.version).toBe(7);
    http.expectNone('/api/games');
  });

  it('creates a new game when the current one is gone on restarting', async () => {
    hub.snapshot = makeGame({ id: 'game-2', version: 1, cells: cellsWithMarks(1) });

    const started = store.newGame();
    http
      .expectOne('/api/games/game-1/restart')
      .flush({ title: 'Not Found' }, { status: 404, statusText: 'Not Found' });
    await tick();
    http.expectOne('/api/games').flush(makeGame({ id: 'game-2' }));
    await started;

    // Including what happened before subscribing, such as the AI's opening move.
    expect(store.game()?.id).toBe('game-2');
    expect(markCount(store.game())).toBe(1);
    expect(store.expired()).toBe(false);
  });

  it('keeps an aborted game pushed before the response to the human move arrives', async () => {
    const move = store.play(0, 0);
    // The AI fails instantly: its push (version 2) overtakes the HTTP response (version 1).
    hub.push(aborted(2));
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }));
    await move;

    expect(store.game()?.status).toBe('Aborted');
    expect(store.game()?.aiFailure).toBe('NoMove');
  });

  it('reports the AI as thinking on its turn until it fails', () => {
    expect(store.aiThinking()).toBe(false);

    hub.push(makeGame({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }));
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
    hub.push(makeGame({ version: 1, cells: cellsWithMarks(1) }));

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

  it('marks the game expired when it is gone after a reconnect', async () => {
    hub.snapshot = null;

    hub.reconnect();
    await tick();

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

describe('GameStore AI thinking time', () => {
  const aiFirst = (overrides: Partial<Game> = {}) =>
    makeGame({
      players: [
        { symbol: 'X', name: 'AI', kind: 'Ai' },
        { symbol: 'O', name: 'You', kind: 'Human' },
      ],
      ...overrides,
    });

  let store: GameStore;
  let hub: FakeGameHub;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    ({ store, hub, http } = setup(600));
  });

  afterEach(() => vi.useRealTimers());

  /** Starts a game with the human moving first. */
  async function startHumanFirst() {
    const started = store.newGame();
    http.expectOne('/api/games').flush(makeGame());
    await started;
  }

  /** Makes the human's first move and gets the Backend's response to it. */
  async function playFirstMove() {
    const move = store.play(0, 0);
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }));
    await move;
  }

  it("holds back the AI's opening move until 0.6 s after the game was started", async () => {
    hub.snapshot = aiFirst({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }); // the AI answered instantly

    const started = store.newGame();
    await vi.advanceTimersByTimeAsync(200);
    http.expectOne('/api/games').flush(aiFirst());
    await started;

    expect(store.aiThinking()).toBe(true);
    await vi.advanceTimersByTimeAsync(399);
    expect(markCount(store.game())).toBe(0);
    await vi.advanceTimersByTimeAsync(1);
    expect(markCount(store.game())).toBe(1);
    expect(store.aiThinking()).toBe(false);
  });

  it("shows the human's move at once and the AI's answer 0.6 s after it", async () => {
    await startHumanFirst();

    const move = store.play(0, 0);
    await vi.advanceTimersByTimeAsync(100);
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }));
    await move;
    hub.push(makeGame({ version: 2, cells: cellsWithMarks(2), currentPlayer: 'X' }));

    expect(store.game()?.version).toBe(1);
    await vi.advanceTimersByTimeAsync(499);
    expect(store.game()?.version).toBe(1);
    await vi.advanceTimersByTimeAsync(1);
    expect(store.game()?.version).toBe(2);
  });

  it('counts the time the AI spent choosing', async () => {
    await startHumanFirst();
    await playFirstMove();

    await vi.advanceTimersByTimeAsync(800);
    hub.push(makeGame({ version: 2, cells: cellsWithMarks(2), currentPlayer: 'X' }));

    expect(store.game()?.version).toBe(2);
  });

  it('holds back an AI failure like a move, even one that overtakes the response to the human move', async () => {
    await startHumanFirst();

    const move = store.play(0, 0);
    hub.push(aborted(2));
    http.expectOne('/api/games/game-1/moves').flush(makeGame({ version: 1, cells: cellsWithMarks(1), currentPlayer: 'O' }));
    await move;

    expect(store.aiThinking()).toBe(true);
    await vi.advanceTimersByTimeAsync(600);
    expect(store.game()?.status).toBe('Aborted');
  });

  it("does not hold back the human's winning move", async () => {
    await startHumanFirst();

    const move = store.play(0, 4);
    http
      .expectOne('/api/games/game-1/moves')
      .flush(makeGame({ version: 9, cells: cellsWithMarks(9), currentPlayer: 'O', status: 'XWon' }));
    await move;

    expect(store.game()?.status).toBe('XWon');
  });

  it('drops a held AI move when a new round starts meanwhile', async () => {
    await startHumanFirst();
    await playFirstMove();
    hub.push(makeGame({ version: 2, cells: cellsWithMarks(2), currentPlayer: 'X' }));

    store.firstPlayer.set('Human');
    const restarted = store.newGame();
    http.expectOne('/api/games/game-1/restart').flush(makeGame({ version: 3 }));
    await restarted;
    await vi.advanceTimersByTimeAsync(1000);

    expect(store.game()?.version).toBe(3);
    expect(markCount(store.game())).toBe(0);
  });
});
