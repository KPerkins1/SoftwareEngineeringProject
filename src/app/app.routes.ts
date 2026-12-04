import { Routes } from '@angular/router';
import { App } from './app';
import { requireAuth } from './auth.guard';
import { Leaderboard } from './leaderboard';
import { Account } from './account';
import { Register } from './register';

export const routes: Routes = [
  { path: '', component: App, title: 'RatCTF' },
  { path: 'register', component: Register, title: 'Create account | RatCTF' },
  { path: 'account', component: Account, canActivate: [requireAuth], title: 'Account | RatCTF' },
  { path: 'leaderboard', component: Leaderboard, canActivate: [requireAuth], title: 'Leaderboard | RatCTF' },
  { path: '**', redirectTo: '' },
];
