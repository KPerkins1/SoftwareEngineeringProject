import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { Leaderboard } from './leaderboard';

describe('Leaderboard', () => {
  it('shows an empty state when there are no scores', async () => {
    await TestBed.configureTestingModule({
      imports: [Leaderboard],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Leaderboard);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/leaderboard').flush([]);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="status"]')?.textContent)
      .toContain('No scores yet.');
    expect((fixture.nativeElement as HTMLElement).querySelector('table')).toBeNull();
    http.verify();
  });

  it('shows a useful message when the leaderboard request fails', async () => {
    await TestBed.configureTestingModule({
      imports: [Leaderboard],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Leaderboard);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/leaderboard').flush(
      { message: 'Unavailable' },
      { status: 500, statusText: 'Server Error' },
    );
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent)
      .toContain('Could not load the leaderboard. Please try again.');
    http.verify();
  });

  it('displays the seeded demo standings in score order', async () => {
    await TestBed.configureTestingModule({
      imports: [Leaderboard],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Leaderboard);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const request = http.expectOne('http://localhost:5000/api/leaderboard');
    expect(request.request.withCredentials).toBe(true);
    request.flush([
      { rank: 1, userId: 'demo-1', displayName: 'Evan', points: 2450, challengesSolved: 12 },
      { rank: 2, userId: 'demo-2', displayName: 'Kaitlynn', points: 2100, challengesSolved: 10 },
      { rank: 3, userId: 'demo-3', displayName: 'Gertrude', points: 1850, challengesSolved: 9 },
      { rank: 4, userId: 'demo-4', displayName: 'Thomas', points: 1425, challengesSolved: 7 },
      { rank: 5, userId: 'demo-5', displayName: 'Nathan', points: 900, challengesSolved: 5 },
    ]);
    fixture.detectChanges();

    const rows = fixture.nativeElement.querySelectorAll('tbody tr') as NodeListOf<HTMLTableRowElement>;
    expect(rows).toHaveLength(5);
    expect((fixture.nativeElement as HTMLElement).querySelector('.signed-in-nav a[href="/account"]')?.textContent?.trim())
      .toBe('Account');
    expect(fixture.nativeElement.textContent).not.toContain('Season 01');
    expect(fixture.nativeElement.textContent).not.toContain('DEMO DATA');
    expect(rows[0].textContent).toContain('Evan');
    expect(rows[0].textContent).toContain('2,450');
    expect(rows[4].textContent).toContain('Nathan');
    expect(rows[4].textContent).toContain('900');
    http.verify();
  });
});
