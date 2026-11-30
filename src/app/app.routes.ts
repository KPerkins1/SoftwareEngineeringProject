import { Routes } from '@angular/router';
import { App } from './app';
import { requireAuth } from './auth.guard';
import { Leaderboard } from './leaderboard';

export const routes: Routes = [
  { path: '', component: App, title: 'RatCTF' },
  { path: 'leaderboard', component: Leaderboard, canActivate: [requireAuth], title: 'Leaderboard | RatCTF' },
  { path: '**', redirectTo: '' },
];
