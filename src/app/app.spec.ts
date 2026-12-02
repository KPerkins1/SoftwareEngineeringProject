import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { App } from './app';

// These tests use a fake HTTP backend so they do not need a running API server.
describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    })
      .compileComponents();
  });

  it('creates a CTF event from trimmed form values', () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'instructor-id',
      email: 'organizer@example.com',
      name: 'Organizer',
      role: 'instructor',
    });
    http.expectOne('http://localhost:5000/api/ctfs').flush([]);

    const component = fixture.componentInstance as unknown as {
      ctfName: string;
      ctfDescription: string;
      createCtf: () => void;
    };
    component.ctfName = '  Night Shift  ';
    component.ctfDescription = '  Capture the hidden signal.  ';
    component.createCtf();

    const request = http.expectOne('http://localhost:5000/api/ctfs');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.body).toEqual({
      name: 'Night Shift',
      description: 'Capture the hidden signal.',
    });
    request.flush({
      id: 'ctf-night-shift',
      name: 'Night Shift',
      description: 'Capture the hidden signal.',
      createdAt: '2026-12-01T00:00:00Z',
      challenges: [],
    });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('.event-item h3')?.textContent).toContain('Night Shift');
    expect(page.querySelector('[role="status"]')?.textContent).toContain('CTF created.');
    http.verify();
  });

  it('uploads a puzzle file with its CTF challenge details', () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'instructor-id',
      email: 'organizer@example.com',
      name: 'Organizer',
      role: 'instructor',
    });
    http.expectOne('http://localhost:5000/api/ctfs').flush([{
      id: 'ctf-night-shift',
      name: 'Night Shift',
      description: '',
      createdAt: '2026-12-01T00:00:00Z',
      challenges: [],
    }]);

    const component = fixture.componentInstance as unknown as {
      challengeNames: Record<string, string>;
      challengeDescriptions: Record<string, string>;
      challengeFlags: Record<string, string>;
      challengePoints: Record<string, number>;
      createChallenge: (ctfId: string, file: File | undefined) => void;
    };
    component.challengeNames['ctf-night-shift'] = 'Hidden Signal';
    component.challengeDescriptions['ctf-night-shift'] = 'Decode the attached transmission.';
    component.challengeFlags['ctf-night-shift'] = 'FLAG{signal_found}';
    component.challengePoints['ctf-night-shift'] = 250;
    const file = new File(['encoded puzzle'], 'signal.txt', { type: 'text/plain' });
    component.createChallenge('ctf-night-shift', file);

    const request = http.expectOne('http://localhost:5000/api/ctfs/ctf-night-shift/challenges');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    const body = request.request.body as FormData;
    expect(body.get('name')).toBe('Hidden Signal');
    expect(body.get('description')).toBe('Decode the attached transmission.');
    expect(body.get('flag')).toBe('FLAG{signal_found}');
    expect(body.get('points')).toBe('250');
    expect((body.get('file') as File).name).toBe('signal.txt');
    request.flush({
      id: 'challenge-signal',
      name: 'Hidden Signal',
      description: 'Decode the attached transmission.',
      points: 250,
      fileName: 'signal.txt',
      fileSize: file.size,
      isSolved: false,
    });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('.challenge-card h4')?.textContent).toContain('Hidden Signal');
    expect(page.querySelector('.success-message')?.textContent).toContain('Puzzle published with signal.txt');
    http.verify();
  });

  it('rejects puzzle files larger than 25 MB without sending an upload request', () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'instructor-id',
      email: 'organizer@example.com',
      name: 'Organizer',
      role: 'instructor',
    });
    http.expectOne('http://localhost:5000/api/ctfs').flush([{
      id: 'ctf-night-shift',
      name: 'Night Shift',
      description: '',
      createdAt: '2026-12-01T00:00:00Z',
      challenges: [],
    }]);

    const component = fixture.componentInstance as unknown as {
      challengeNames: Record<string, string>;
      challengeDescriptions: Record<string, string>;
      challengeFlags: Record<string, string>;
      challengePoints: Record<string, number>;
      createChallenge: (ctfId: string, file: File | undefined) => void;
    };
    component.challengeNames['ctf-night-shift'] = 'Hidden Signal';
    component.challengeDescriptions['ctf-night-shift'] = 'Decode the transmission.';
    component.challengeFlags['ctf-night-shift'] = 'FLAG{signal_found}';
    component.challengePoints['ctf-night-shift'] = 250;
    const oversizedFile = {
      name: 'large-signal.zip',
      size: 25 * 1024 * 1024 + 1,
    } as unknown as File;
    component.createChallenge('ctf-night-shift', oversizedFile);
    fixture.detectChanges();

    expect(http.match('http://localhost:5000/api/ctfs/ctf-night-shift/challenges')).toHaveLength(0);
    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent)
      .toContain('Puzzle files must be 25 MB or smaller.');
    http.verify();
  });

  it('publishes a puzzle and checks submitted flags', async () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.leaderboard-nav')).toBeNull();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: '1',
      email: 'demo@example.com',
      name: 'Demo User',
      role: 'instructor',
    });
    http.expectOne('http://localhost:5000/api/ctfs').flush([]);
    fixture.detectChanges();

    // The test starts with a signed-in user and an empty CTF library.
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Capture the flags.');
    const leaderboardLink = compiled.querySelector<HTMLAnchorElement>('.leaderboard-nav');
    expect(leaderboardLink?.getAttribute('href')).toBe('/leaderboard');
    expect(leaderboardLink?.target).toBe('');
    expect(leaderboardLink?.textContent?.trim()).toBe('Leaderboard');
    expect(compiled.querySelector('.signed-in-nav a[href="/account"]')?.textContent?.trim()).toBe('Account');
    expect(compiled.querySelector('.dashboard-heading .sign-out-button')).toBeNull();

    const component = fixture.componentInstance as unknown as {
      ctfName: string;
      createCtf: () => void;
      challengeNames: Record<string, string>;
      challengeDescriptions: Record<string, string>;
      challengeFlags: Record<string, string>;
      challengePoints: Record<string, number>;
      flagAnswers: Record<string, string>;
      editCtfName: string;
      editCtfDescription: string;
      editChallengeName: string;
      editChallengeDescription: string;
      editChallengeFlag: string;
      editChallengePoints: number;
      startEditCtf: (ctf: { id: string; name: string; description: string }) => void;
      saveCtf: (ctfId: string) => void;
      startEditChallenge: (ctfId: string, challenge: { id: string; name: string; description: string; points: number }) => void;
      saveChallenge: (ctfId: string, challengeId: string, file: File | undefined) => void;
      deleteChallenge: (ctfId: string, challenge: { id: string; name: string }) => void;
      deleteCtf: (ctf: { id: string; name: string }) => void;
      createChallenge: (ctfId: string, file: File | undefined) => void;
      submitFlag: (ctfId: string, challengeId: string) => void;
    };
    component.ctfName = 'Night Shift';
    component.createCtf();

    // Creating an event should send its form values to the CTF endpoint.
    const createRequest = http.expectOne('http://localhost:5000/api/ctfs');
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.body).toEqual({ name: 'Night Shift', description: '' });
    const ctf = {
      id: 'ctf-1',
      name: 'Night Shift',
      description: '',
      createdAt: '2026-11-03T00:00:00Z',
      challenges: [],
    };
    createRequest.flush(ctf);
    fixture.detectChanges();

    expect(compiled.querySelector('.event-item h3')?.textContent).toContain('Night Shift');

    component.challengeNames['ctf-1'] = 'Hidden Signal';
    component.challengeDescriptions['ctf-1'] = 'Decode the attached transmission.';
    component.challengeFlags['ctf-1'] = 'FLAG{signal_found}';
    component.challengePoints['ctf-1'] = 250;
    const file = new File(['encoded puzzle'], 'signal.txt', { type: 'text/plain' });
    component.createChallenge('ctf-1', file);

    // Puzzle details and the optional file travel together as multipart form data.
    const challengeRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1/challenges');
    expect(challengeRequest.request.method).toBe('POST');
    const body = challengeRequest.request.body as FormData;
    expect(body.get('name')).toBe('Hidden Signal');
    expect(body.get('flag')).toBe('FLAG{signal_found}');
    expect((body.get('file') as File).name).toBe('signal.txt');
    const challenge = {
      id: 'challenge-1',
      name: 'Hidden Signal',
      description: 'Decode the attached transmission.',
      points: 250,
      fileName: 'signal.txt',
      fileSize: file.size,
      isSolved: false,
    };
    challengeRequest.flush(challenge);
    fixture.detectChanges();

    expect(compiled.querySelector('.challenge-card')?.textContent).toContain('Hidden Signal');
    expect(compiled.querySelector('.challenge-card')?.textContent).not.toContain('FLAG{signal_found}');

    component.flagAnswers['challenge-1'] = 'wrong-answer';
    component.submitFlag('ctf-1', 'challenge-1');
    // A wrong guess should show feedback without marking the puzzle solved.
    const wrongFlagRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1/challenges/challenge-1/submit');
    expect(wrongFlagRequest.request.body).toEqual({ flag: 'wrong-answer' });
    wrongFlagRequest.flush({ correct: false, message: 'Incorrect flag. Try again.', points: 0 });
    fixture.detectChanges();
    expect(compiled.querySelector('.challenge-feedback')?.textContent).toContain('Incorrect flag');

    component.flagAnswers['challenge-1'] = 'FLAG{signal_found}';
    component.submitFlag('ctf-1', 'challenge-1');
    // A correct guess should update the puzzle to its solved state.
    const correctFlagRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1/challenges/challenge-1/submit');
    correctFlagRequest.flush({ correct: true, message: 'Correct flag!', points: 250 });
    fixture.detectChanges();

    expect(compiled.querySelector('.solved-label')?.textContent).toContain('Solved');

    // Saving event edits should send a PUT and show the returned event details.
    component.startEditCtf(ctf);
    component.editCtfName = 'Night Shift Finals';
    component.editCtfDescription = 'Updated event details';
    component.saveCtf('ctf-1');
    const updateCtfRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1');
    expect(updateCtfRequest.request.method).toBe('PUT');
    const updatedCtf = {
      ...ctf,
      name: 'Night Shift Finals',
      description: 'Updated event details',
      challenges: [{ ...challenge, isSolved: true }],
    };
    updateCtfRequest.flush(updatedCtf);
    fixture.detectChanges();
    expect(compiled.querySelector('.event-item h3')?.textContent).toContain('Night Shift Finals');

    // A blank replacement flag means the current answer should stay unchanged.
    component.startEditChallenge('ctf-1', challenge);
    component.editChallengeName = 'Hidden Signal 2';
    component.editChallengeDescription = 'Read the updated transmission.';
    component.editChallengeFlag = '';
    component.editChallengePoints = 300;
    component.saveChallenge('ctf-1', 'challenge-1', undefined);
    const updateChallengeRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1/challenges/challenge-1');
    expect(updateChallengeRequest.request.method).toBe('PUT');
    const updateBody = updateChallengeRequest.request.body as FormData;
    expect(updateBody.get('flag')).toBe('');
    expect(updateBody.get('points')).toBe('300');
    updateChallengeRequest.flush({ ...challenge, name: 'Hidden Signal 2', points: 300, isSolved: true });
    fixture.detectChanges();
    expect(compiled.querySelector('.challenge-card h4')?.textContent).toContain('Hidden Signal 2');

    // After confirmation, each delete should call the API and remove the item from the view.
    vi.spyOn(globalThis, 'confirm').mockReturnValue(true);
    component.deleteChallenge('ctf-1', { id: 'challenge-1', name: 'Hidden Signal 2' });
    const deleteChallengeRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1/challenges/challenge-1');
    expect(deleteChallengeRequest.request.method).toBe('DELETE');
    deleteChallengeRequest.flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();
    expect(compiled.querySelector('.challenge-card')).toBeNull();

    component.deleteCtf({ id: 'ctf-1', name: 'Night Shift Finals' });
    const deleteCtfRequest = http.expectOne('http://localhost:5000/api/ctfs/ctf-1');
    expect(deleteCtfRequest.request.method).toBe('DELETE');
    deleteCtfRequest.flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();
    expect(compiled.querySelector('.event-item')).toBeNull();
    http.verify();
  });

  it('lets players view and solve CTFs without seeing organizer tools', async () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: '2',
      email: 'player@example.com',
      name: 'Player One',
      role: 'player',
    });
    http.expectOne('http://localhost:5000/api/ctfs').flush([
      {
        id: 'ctf-1',
        name: 'Night Shift',
        description: '',
        createdAt: '2026-12-01T00:00:00Z',
        challenges: [
          {
            id: 'challenge-1',
            name: 'Hidden Signal',
            description: 'Decode the signal.',
            points: 100,
            fileName: null,
            fileSize: null,
            isSolved: false,
          },
        ],
      },
    ]);
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('.create-panel')).toBeNull();
    expect(page.querySelector('.challenge-create')).toBeNull();
    expect(page.querySelector('.event-tools button')).toBeNull();
    expect(page.querySelector('.challenge-tools button')).toBeNull();
    expect(page.querySelector('.flag-form')).not.toBeNull();
    http.verify();
  });
});
