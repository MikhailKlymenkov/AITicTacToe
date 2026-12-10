import { Component, computed, input, output } from '@angular/core';
import { BoardPosition, Cell } from '../../models/game.models';
import { SymbolIcon } from '../symbol-icon/symbol-icon';

export type CellSelection = BoardPosition;

@Component({
  selector: 'app-board',
  imports: [SymbolIcon],
  templateUrl: './board.html',
  styleUrl: './board.scss',
})
export class Board {
  readonly cells = input.required<Cell[][]>();
  /** Cells cannot be clicked (e.g. it is not the human's turn). */
  readonly disabled = input(false);
  /** The board cannot be played at all (offline / game over); empty cells are dimmed. */
  readonly inactive = input(false);
  /** Cells to highlight as the winning line, as reported by the Backend. */
  readonly winningLine = input<BoardPosition[]>([]);
  readonly cellSelected = output<CellSelection>();

  private readonly winningCells = computed(() => new Set(this.winningLine().map((p) => key(p.row, p.column))));

  protected isWinning(row: number, column: number): boolean {
    return this.winningCells().has(key(row, column));
  }

  protected label(row: number, column: number, cell: Cell): string {
    const label = `Row ${row + 1}, column ${column + 1}: ${cell ?? 'empty'}`;
    return this.isWinning(row, column) ? `${label}, winning line` : label;
  }
}

function key(row: number, column: number): string {
  return `${row},${column}`;
}
