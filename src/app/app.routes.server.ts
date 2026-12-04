import { RenderMode, ServerRoute } from '@angular/ssr';

// Prerender the app's current route when Angular builds the server output.
export const serverRoutes: ServerRoute[] = [
  {
    path: 'leaderboard',
    renderMode: RenderMode.Client
  },
  {
    path: 'account',
    renderMode: RenderMode.Client
  },
  {
    path: 'register',
    renderMode: RenderMode.Client
  },
  {
    path: '**',
    renderMode: RenderMode.Prerender
  }
];
