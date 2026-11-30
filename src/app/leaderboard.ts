import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

interface LeaderboardEntry {
  rank: number;
  userId: string;
  displayName: string;
  points: number;
  challengesSolved: number;
}

@Component({
  selector: 'app-leaderboard',
  styleUrl: './leaderboard.css',
  templateUrl: './leaderboard.html',
})
export class Leaderboard {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly entries = signal<LeaderboardEntry[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');

  constructor() {
    this.http
      .get<LeaderboardEntry[]>('http://localhost:5000/api/leaderboard', { withCredentials: true })
      .subscribe({
        next: (entries) => {
          this.entries.set(entries);
          this.loading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.loading.set(false);
          if (error.status === 401) {
            void this.router.navigateByUrl('/');
            return;
          }

          this.errorMessage.set('Could not load the leaderboard. Please try again.');
        },
      });
  }
}
