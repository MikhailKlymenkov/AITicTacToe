// Mirrors the Backend contracts in AITicTacToe.Api/Contracts.

/** Fixed game rules, as in AITicTacToe.Api/Domain/GameRules.cs. */
export const BOARD_SIZE = 8;
export const WIN_LENGTH = 5;

export type PlayerSymbol = 'X' | 'O';
export type Cell = PlayerSymbol | null;
export type GameStatus = 'InProgress' | 'XWon' | 'OWon' | 'Draw';
export type PlayerKind = 'Human' | 'Ai';

/** Why the AI could not take its turn; the game waits for a retry. */
export type AiMoveFailureReason = 'NoMove' | 'InvalidMove' | 'Error';

export interface Player {
  symbol: PlayerSymbol;
  name: string;
  kind: PlayerKind;
}

/** A Human vs AI game. Whoever moves first plays X. */
export interface Game {
  id: string;
  /** Increases with every change; the state with the highest version is the newest. */
  version: number;
  status: GameStatus;
  currentPlayer: PlayerSymbol;
  moveCount: number;
  /** Set when the AI could not take its turn. */
  aiFailure: AiMoveFailureReason | null;
  /** Ordered by turn: the X player first. */
  players: Player[];
  /** Row-major BOARD_SIZE × BOARD_SIZE grid. */
  cells: Cell[][];
}

export interface CreateGameRequest {
  firstPlayer: PlayerKind;
}

export interface MakeMoveRequest {
  row: number;
  column: number;
}
