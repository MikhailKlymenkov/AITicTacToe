import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BACKEND_WAIT_TIMES, BackendStatus, BackendWaitTimes, HEALTH_URL } from './backend-status';

/** Lets pending promise continuations and zero-delay timers (such as the retry pause) run. */
async function tick(): Promise<void> {
  for (let i = 0; i < 3; i++) await new Promise<void>((resolve) => setTimeout(resolve));
}

function setup(waitTimes: BackendWaitTimes) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: BACKEND_WAIT_TIMES, useValue: waitTimes },
    ],
  });
  return { status: TestBed.inject(BackendStatus), http: TestBed.inject(HttpTestingController) };
}

describe('BackendStatus', () => {
  it('asks the server right away and is ready when it answers', async () => {
    const { status, http } = setup({ attempt: 1_000, retryDelay: 0, giveUpAfter: 1_000 });
    expect(status.state()).toBe('checking');

    http.expectOne(HEALTH_URL).flush('Healthy');
    await tick();

    expect(status.state()).toBe('ready');
  });

  it('keeps asking while the server fails, until it answers', async () => {
    const { status, http } = setup({ attempt: 1_000, retryDelay: 0, giveUpAfter: 60_000 });

    http.expectOne(HEALTH_URL).flush('', { status: 503, statusText: 'Service Unavailable' });
    await tick();
    http.expectOne(HEALTH_URL).error(new ProgressEvent('error'));
    await tick();
    expect(status.state()).toBe('checking');

    http.expectOne(HEALTH_URL).flush('Healthy');
    await tick();
    expect(status.state()).toBe('ready');
  });

  it('gives up when the server does not answer in time, and can be asked to try again', async () => {
    const { status, http } = setup({ attempt: 1_000, retryDelay: 0, giveUpAfter: 0 });

    http.expectOne(HEALTH_URL).error(new ProgressEvent('error'));
    await tick();
    expect(status.state()).toBe('unreachable');

    const retried = status.check();
    expect(status.state()).toBe('checking');
    http.expectOne(HEALTH_URL).flush('Healthy');
    await retried;
    expect(status.state()).toBe('ready');
  });

  it('asks no more once the server is ready', async () => {
    const { status, http } = setup({ attempt: 1_000, retryDelay: 0, giveUpAfter: 1_000 });
    http.expectOne(HEALTH_URL).flush('Healthy');
    await tick();

    await status.check();

    http.expectNone(HEALTH_URL);
  });
});
