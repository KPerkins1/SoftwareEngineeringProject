import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { Account } from './account';

describe('Account', () => {
  it('displays the signed-in user details and section navigation', async () => {
    await TestBed.configureTestingModule({
      imports: [Account],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '', children: [] }]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Account);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const request = http.expectOne('http://localhost:5000/api/auth/me');
    expect(request.request.withCredentials).toBe(true);
    request.flush({
      id: 'user-id',
      email: 'owl@example.com',
      name: 'Night Owl',
      role: 'player',
      createdAt: '2026-12-01T00:00:00Z',
    });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('h1')?.textContent).toContain('Your account');
    expect(page.querySelector('.account-details')?.textContent).toContain('Night Owl');
    expect(page.querySelector('.account-details')?.textContent).toContain('owl@example.com');
    expect(page.querySelector('.signed-in-nav a[href="/account"]')?.textContent?.trim()).toBe('Account');
    expect(page.querySelector('.signed-in-nav a[href="/leaderboard"]')?.textContent?.trim()).toBe('Leaderboard');
    expect(page.querySelector('.signed-in-nav a[href="/"]')).toBeNull();
    expect(page.querySelector('.admin-account-panel')).toBeNull();
    expect(page.querySelector('.home-link')?.textContent).toContain('Return to home');
    expect(page.querySelector<HTMLAnchorElement>('.home-link')?.getAttribute('href')).toBe('/');

    page.querySelector<HTMLButtonElement>('.account-sign-out')?.click();
    const logoutRequest = http.expectOne('http://localhost:5000/api/auth/logout');
    expect(logoutRequest.request.method).toBe('POST');
    expect(logoutRequest.request.withCredentials).toBe(true);
    logoutRequest.flush({});
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/');
    http.verify();
  });

  it('shows an error and re-enables sign out when the request fails', async () => {
    await TestBed.configureTestingModule({
      imports: [Account],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '', children: [] }]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Account);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'user-id',
      email: 'owl@example.com',
      name: 'Night Owl',
      role: 'player',
      createdAt: '2026-12-01T00:00:00Z',
    });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    page.querySelector<HTMLButtonElement>('.account-sign-out')?.click();
    http.expectOne('http://localhost:5000/api/auth/logout').flush(
      { message: 'Unavailable' },
      { status: 500, statusText: 'Server Error' },
    );
    fixture.detectChanges();

    expect(page.querySelector('[role="alert"]')?.textContent)
      .toContain('Could not sign out. Please try again.');
    expect(page.querySelector<HTMLButtonElement>('.account-sign-out')?.disabled).toBe(false);
    http.verify();
  });

  it('does not show elevated-account tools to an instructor', async () => {
    await TestBed.configureTestingModule({
      imports: [Account],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '', children: [] }]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Account);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'instructor-id',
      email: 'instructor@example.com',
      name: 'Instructor One',
      role: 'instructor',
      createdAt: '2026-12-01T00:00:00Z',
    });
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.admin-account-panel')).toBeNull();
    http.verify();
  });

  it('allows admins to create instructor and admin accounts', async () => {
    await TestBed.configureTestingModule({
      imports: [Account],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '', children: [] }]),
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(Account);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('http://localhost:5000/api/auth/me').flush({
      id: 'admin-id',
      email: 'admin@example.com',
      name: 'Admin User',
      role: 'admin',
      createdAt: '2026-12-01T00:00:00Z',
    });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('.admin-account-panel')).not.toBeNull();
    const component = fixture.componentInstance as unknown as {
      privilegedUsername: string;
      privilegedEmail: string;
      privilegedPassword: string;
      privilegedRole: 'instructor' | 'admin';
      createPrivilegedAccount: () => void;
    };
    component.privilegedUsername = 'Instructor One';
    component.privilegedEmail = 'instructor@example.com';
    component.privilegedPassword = 'temporary-password';
    component.privilegedRole = 'instructor';
    component.createPrivilegedAccount();

    const createRequest = http.expectOne('http://localhost:5000/api/admin/accounts');
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.withCredentials).toBe(true);
    expect(createRequest.request.body).toEqual({
      username: 'Instructor One',
      email: 'instructor@example.com',
      password: 'temporary-password',
      role: 'instructor',
    });
    createRequest.flush({
      id: 'instructor-id',
      email: 'instructor@example.com',
      name: 'Instructor One',
      role: 'instructor',
      createdAt: '2026-12-01T00:00:00Z',
    }, { status: 201, statusText: 'Created' });
    fixture.detectChanges();

    expect(page.querySelector('.account-success')?.textContent).toContain('Created instructor account');

    component.privilegedUsername = 'Admin Two';
    component.privilegedEmail = 'admin-two@example.com';
    component.privilegedPassword = 'temporary-password-2';
    component.privilegedRole = 'admin';
    component.createPrivilegedAccount();
    const createAdminRequest = http.expectOne('http://localhost:5000/api/admin/accounts');
    expect(createAdminRequest.request.body).toEqual({
      username: 'Admin Two',
      email: 'admin-two@example.com',
      password: 'temporary-password-2',
      role: 'admin',
    });
    createAdminRequest.flush({
      id: 'admin-two-id',
      email: 'admin-two@example.com',
      name: 'Admin Two',
      role: 'admin',
      createdAt: '2026-12-01T00:00:00Z',
    }, { status: 201, statusText: 'Created' });
    fixture.detectChanges();

    expect(page.querySelector('.account-success')?.textContent).toContain('Created admin account');
    http.verify();
  });
});
