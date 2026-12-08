import { Component, input, output } from '@angular/core';
import { Cell } from '../../models/game.models';
import { SymbolIcon } from '../symbol-icon/symbol-icon';

export interface CellSelection {
  row: number;
  column: number;
}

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
  readonly cellSelected = output<CellSelection>();

  protected label(row: number, column: number, cell: Cell): string {
    return `Row ${row + 1}, column ${column + 1}: ${cell ?? 'empty'}`;
  }
}
