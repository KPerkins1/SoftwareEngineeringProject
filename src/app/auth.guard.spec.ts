import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, Observable } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { requireAuth } from './auth.guard';

describe('requireAuth', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('allows an authenticated session to open the leaderboard', async () => {
    const decision = TestBed.runInInjectionContext(() => requireAuth(
      {} as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ));
    const result = firstValueFrom(decision as Observable<boolean | UrlTree>);

    const request = http.expectOne('http://localhost:5000/api/auth/me');
    expect(request.request.withCredentials).toBe(true);
    request.flush({ id: '1', email: 'demo@example.com', name: 'Demo User' });

    expect(await result).toBe(true);
  });

  it('redirects an unauthenticated visitor to the homepage', async () => {
    const decision = TestBed.runInInjectionContext(() => requireAuth(
      {} as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ));
    const result = firstValueFrom(decision as Observable<boolean | UrlTree>);

    http.expectOne('http://localhost:5000/api/auth/me').flush(
      { message: 'Unauthorized' },
      { status: 401, statusText: 'Unauthorized' },
    );

    const redirect = await result;
    expect(redirect instanceof UrlTree).toBe(true);
    expect(TestBed.inject(Router).serializeUrl(redirect as UrlTree)).toBe('/');
  });
});
