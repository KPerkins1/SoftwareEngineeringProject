import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

interface AccountProfile {
  id: string;
  email: string;
  name: string;
  role: string;
  createdAt: string;
}

@Component({
  imports: [DatePipe, FormsModule],
  selector: 'app-account',
  styleUrl: './account.css',
  templateUrl: './account.html',
})
export class Account {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly profile = signal<AccountProfile | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly signingOut = signal(false);
  protected readonly signOutErrorMessage = signal('');
  protected readonly creatingPrivilegedAccount = signal(false);
  protected readonly privilegedAccountError = signal('');
  protected readonly privilegedAccountNotice = signal('');
  protected privilegedUsername = '';
  protected privilegedEmail = '';
  protected privilegedPassword = '';
  protected privilegedRole: 'instructor' | 'admin' = 'instructor';

  constructor() {
    this.http
      .get<AccountProfile>('http://localhost:5000/api/auth/me', { withCredentials: true })
      .subscribe({
        next: (profile) => {
          this.profile.set(profile);
          this.loading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(error.status === 401
            ? 'Your session has expired. Please sign in again.'
            : 'Could not load your account. Please try again.');
          this.loading.set(false);
          if (error.status === 401) void this.router.navigateByUrl('/');
        },
      });
  }

  protected logout(): void {
    this.signingOut.set(true);
    this.signOutErrorMessage.set('');
    this.http
      .post('http://localhost:5000/api/auth/logout', {}, { withCredentials: true })
      .subscribe({
        next: () => void this.router.navigateByUrl('/'),
        error: () => {
          this.signingOut.set(false);
          this.signOutErrorMessage.set('Could not sign out. Please try again.');
        },
      });
  }

  protected createPrivilegedAccount(): void {
    this.creatingPrivilegedAccount.set(true);
    this.privilegedAccountError.set('');
    this.privilegedAccountNotice.set('');
    this.http
      .post<AccountProfile>(
        'http://localhost:5000/api/admin/accounts',
        {
          username: this.privilegedUsername.trim(),
          email: this.privilegedEmail.trim(),
          password: this.privilegedPassword,
          role: this.privilegedRole,
        },
        { withCredentials: true },
      )
      .subscribe({
        next: (account) => {
          this.privilegedAccountNotice.set(`Created ${account.role} account for ${account.name}.`);
          this.privilegedUsername = '';
          this.privilegedEmail = '';
          this.privilegedPassword = '';
          this.privilegedRole = 'instructor';
          this.creatingPrivilegedAccount.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.privilegedAccountError.set(error.error?.message ?? 'Could not create the account. Please try again.');
          this.creatingPrivilegedAccount.set(false);
        },
      });
  }
}
