import { Component, inject } from '@angular/core';
import { Board, CellSelection } from './components/board/board';
import { GameControls } from './components/game-controls/game-controls';
import { GameStatus } from './components/game-status/game-status';
import { PlayerCard } from './components/player-card/player-card';
import { StartScreen } from './components/start-screen/start-screen';
import { GameStore } from './services/game-store';

@Component({
  selector: 'app-root',
  imports: [Board, GameControls, GameStatus, PlayerCard, StartScreen],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly store = inject(GameStore);

  protected onCellSelected({ row, column }: CellSelection): void {
    void this.store.play(row, column);
  }
}
