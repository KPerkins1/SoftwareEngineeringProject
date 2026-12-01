import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

interface RegisterResponse {
  id: string;
  email: string;
  name: string;
  role: string;
  createdAt: string;
}

@Component({
  imports: [FormsModule],
  selector: 'app-register',
  styleUrl: './register.css',
  templateUrl: './register.html',
})
export class Register {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly busy = signal(false);
  protected readonly errorMessage = signal('');
  protected username = '';
  protected email = '';
  protected password = '';

  protected register(): void {
    this.busy.set(true);
    this.errorMessage.set('');
    this.http
      .post<RegisterResponse>(
        'http://localhost:5000/api/auth/register',
        { username: this.username.trim(), email: this.email.trim(), password: this.password },
        { withCredentials: true },
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/account'),
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(error.error?.message ?? 'Could not create your account. Please try again.');
          this.busy.set(false);
        },
      });
  }
}
