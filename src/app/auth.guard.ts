import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of, throwError } from 'rxjs';

interface CurrentUser {
  id: string;
  email: string;
  name: string;
}

export const requireAuth: CanActivateFn = () => {
  const http = inject(HttpClient);
  const router = inject(Router);

  return http
    .get<CurrentUser>('http://localhost:5000/api/auth/me', { withCredentials: true })
    .pipe(
      map(() => true),
      catchError((error: HttpErrorResponse) => error.status === 401
        ? of(router.createUrlTree(['/']))
        : throwError(() => error),
      ),
    );
};
