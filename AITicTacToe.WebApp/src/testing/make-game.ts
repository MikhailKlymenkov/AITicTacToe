import { BOARD_SIZE, Cell, Game } from '../app/models/game.models';

/** A new game in progress, the human moving first as X; `overrides` replace any field. */
export function makeGame(overrides: Partial<Game> = {}): Game {
  return {
    id: 'game-1',
    version: 0,
    status: 'InProgress',
    currentPlayer: 'X',
    aiFailure: null,
    players: [
      { symbol: 'X', name: 'You', kind: 'Human' },
      { symbol: 'O', name: 'AI', kind: 'Ai' },
    ],
    winningLine: [],
    cells: cellsWithMarks(0),
    ...overrides,
  };
}

/** A board with `count` marks, X and O in turn, filling the cells in row-major order. */
export function cellsWithMarks(count: number): Cell[][] {
  return Array.from({ length: BOARD_SIZE }, (_, row) =>
    Array.from({ length: BOARD_SIZE }, (_, column): Cell => {
      const index = row * BOARD_SIZE + column;
      return index >= count ? null : index % 2 === 0 ? 'X' : 'O';
    }),
  );
}

/** How many marks a game's board holds. */
export function markCount(game: Game | null | undefined): number {
  return game?.cells.flat().filter((cell) => cell !== null).length ?? 0;
}
