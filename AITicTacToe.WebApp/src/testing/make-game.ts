import { BOARD_SIZE, Cell, Game } from '../app/models/game.models';

/** A new game in progress, the human moving first as X; `overrides` replace any field. */
export function makeGame(overrides: Partial<Game> = {}): Game {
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
