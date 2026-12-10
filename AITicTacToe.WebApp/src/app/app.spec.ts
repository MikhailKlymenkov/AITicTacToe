import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideFakeGameHub } from '../testing/fake-game-hub';
import { makeGame } from '../testing/make-game';
import { App } from './app';

describe('App', () => {
  async function setup() {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideFakeGameHub()],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const button = (text: string) =>
      [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;
    return { fixture, element, button, http: TestBed.inject(HttpTestingController) };
  }

  it('opens on the start screen without creating a game', async () => {
    const { element, button, http } = await setup();

    expect(element.querySelector('app-start-screen')).not.toBeNull();
    expect(element.querySelectorAll('.cell').length).toBe(0);
    expect(button('AI').getAttribute('aria-checked')).toBe('true');
    http.expectNone('/api/games');
  });

  it('starts a game with the chosen first player and then shows the board', async () => {
    const { fixture, element, button, http } = await setup();

    button('You').click();
    button('Start').click();
    const request = http.expectOne('/api/games');
    expect(request.request.body).toEqual({ firstPlayer: 'Human' });
    request.flush(makeGame());
    await fixture.whenStable();

    expect(element.querySelector('app-start-screen')).toBeNull();
    expect(element.querySelectorAll('.cell').length).toBe(64);
  });

  it('stays on the start screen and explains why when the game cannot be started', async () => {
    const { fixture, element, button, http } = await setup();

    button('Start').click();
    http.expectOne('/api/games').error(new ProgressEvent('error'));
    await fixture.whenStable();

    expect(element.querySelector('app-start-screen')).not.toBeNull();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('server is not responding');
    expect(button('Start').disabled).toBe(false);
  });
});
