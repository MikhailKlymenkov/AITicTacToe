import { Component, inject } from '@angular/core';
import { GameStore } from '../../services/game-store';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { FirstPlayerPicker } from '../first-player-picker/first-player-picker';

@Component({
  selector: 'app-game-controls',
  imports: [ConfirmDialog, FirstPlayerPicker],
  templateUrl: './game-controls.html',
  styleUrl: './game-controls.scss',
})
export class GameControls {
  protected readonly store = inject(GameStore);
}
