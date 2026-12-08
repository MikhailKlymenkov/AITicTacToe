import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideFakeGameHub } from '../testing/fake-game-hub';
import { App } from './app';

describe('App', () => {
  it('renders an empty 8x8 board before the Backend responds', async () => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideFakeGameHub()],
    });
    const http = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelectorAll('.cell').length).toBe(64);
    http.expectOne('/api/games');
  });
});
