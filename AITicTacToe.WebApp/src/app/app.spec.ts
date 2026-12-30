import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideFakeGameHub } from '../testing/fake-game-hub';
import { makeGame } from '../testing/make-game';
import { App } from './app';
import { BACKEND_WAIT_TIMES, HEALTH_URL } from './services/backend-status';

/** Lets pending promise continuations and timers run. */
const tick = () => new Promise<void>((resolve) => setTimeout(resolve));

describe('App', () => {
  /** Opens the app; the start screen's health check gets the given answer (`checking`: none yet). */
  async function setup(backend: 'ready' | 'unreachable' | 'checking' = 'ready') {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideFakeGameHub(),
        // Give up after the first failed health check, so 'unreachable' needs no waiting.
        { provide: BACKEND_WAIT_TIMES, useValue: { attempt: 1_000, retryDelay: 0, giveUpAfter: 0 } },
      ],
    });
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const health = http.expectOne(HEALTH_URL);
    if (backend === 'ready') health.flush('Healthy');
    if (backend === 'unreachable') health.error(new ProgressEvent('error'));
    await tick();
    fixture.detectChanges();

    const element: HTMLElement = fixture.nativeElement;
    const button = (text: string) =>
      [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;
    return { fixture, element, button, http };
  }

  it('keeps Start unavailable until the server answers', async () => {
    const { button } = await setup('checking');

    expect(button('Start')).toBeUndefined();
    expect(button('Preparing the AI…').disabled).toBe(true);
  });

  it('offers to try again when the server does not answer, and enables Start once it does', async () => {
    const { fixture, element, button, http } = await setup('unreachable');

    expect(button('Start')).toBeUndefined();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('server is not responding');

    button('Try again').click();
    http.expectOne(HEALTH_URL).flush('Healthy');
    await tick();
    fixture.detectChanges();

    expect(button('Start').disabled).toBe(false);
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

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
