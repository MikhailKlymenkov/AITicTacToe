import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideFakeGameHub } from '../../../testing/fake-game-hub';
import { makeGame } from '../../../testing/make-game';
import { Game } from '../../models/game.models';
import { GameStore } from '../../services/game-store';
import { GameControls } from './game-controls';

describe('GameControls', () => {
  // jsdom does not implement the modal methods of <dialog>; emulate their effect on `open`.
  beforeAll(() => {
    HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
      this.open = true;
    };
    HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
      this.open = false;
    };
  });

  function setup(game: Game = makeGame()) {
    TestBed.configureTestingModule({
      imports: [GameControls],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideFakeGameHub()],
    });
    TestBed.inject(GameStore).game.set(game);
    const fixture = TestBed.createComponent(GameControls);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const dialog = element.querySelector('dialog')!;
    const button = (text: string) =>
      [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;
    return { http: TestBed.inject(HttpTestingController), dialog, button };
  }

  it('asks for confirmation before starting a new game', () => {
    const { http, dialog, button } = setup();

    button('New game').click();

    expect(dialog.open).toBe(true);
    http.expectNone('/api/games');

    button('Start new game').click();

    expect(dialog.open).toBe(false);
    expect(http.expectOne('/api/games').request.body).toEqual({ firstPlayer: 'Ai' });
  });

  it('does nothing when the confirmation is cancelled', () => {
    const { http, dialog, button } = setup();

    button('New game').click();
    button('Cancel').click();

    expect(dialog.open).toBe(false);
    http.expectNone('/api/games');
  });

  it('starts a new game without asking once the game is over', () => {
    const { http, dialog, button } = setup(makeGame({ status: 'Aborted', aiFailure: 'Error' }));

    button('New game').click();

    expect(dialog.open).toBe(false);
    http.expectOne('/api/games');
  });
});
