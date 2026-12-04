import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { Register } from './register';

describe('Register', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'account', children: [] }]),
      ],
    }).compileComponents();
  });

  it('creates an account and continues to the account page', async () => {
    const fixture = TestBed.createComponent(Register);
    const http = TestBed.inject(HttpTestingController);
    const component = fixture.componentInstance as unknown as {
      username: string;
      email: string;
      password: string;
      register: () => void;
    };
    component.username = '  Night Owl  ';
    component.email = 'owl@example.com';
    component.password = 'a-secure-password';
    component.register();

    const request = http.expectOne('http://localhost:5000/api/auth/register');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.body).toEqual({
      username: 'Night Owl',
      email: 'owl@example.com',
      password: 'a-secure-password',
    });
    request.flush(
      { id: 'user-id', email: 'owl@example.com', name: 'Night Owl', role: 'player', createdAt: '2026-12-01T00:00:00Z' },
      { status: 201, statusText: 'Created' },
    );
    await fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/account');
    http.verify();
  });

  it('shows the API message when the email is already in use', () => {
    const fixture = TestBed.createComponent(Register);
    const http = TestBed.inject(HttpTestingController);
    const component = fixture.componentInstance as unknown as {
      username: string;
      email: string;
      password: string;
      register: () => void;
    };
    component.username = 'Night Owl';
    component.email = 'owl@example.com';
    component.password = 'a-secure-password';
    component.register();

    http.expectOne('http://localhost:5000/api/auth/register').flush(
      { message: 'An account with that email already exists.' },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent)
      .toContain('An account with that email already exists.');
    http.verify();
  });

  it('disables submission while required registration fields are empty', async () => {
    const fixture = TestBed.createComponent(Register);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const submit = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.register-submit');
    expect(submit?.disabled).toBe(true);

    http.expectNone('http://localhost:5000/api/auth/register');
    http.verify();
  });
});
