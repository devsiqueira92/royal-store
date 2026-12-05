import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { EMPTY, Observable, tap } from 'rxjs';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { environment } from '@root/src/environments/environment';
import { LaunchSignupRequest, LaunchTerms } from '../interfaces/launch.interface';

/** Says only that this browser was counted. It identifies nobody and is never sent. */
const VISITED_KEY = 'axius-launch-visited';

@Injectable({ providedIn: 'root' })
export class LaunchService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/launch`;
  /** The page shows its own messages, and a visitor must never be sent to the sign-in screen. */
  private readonly options = { context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true) };

  getTerms(): Observable<LaunchTerms> {
    return this.http.get<LaunchTerms>(`${this.apiUrl}/terms`, this.options);
  }

  signUp(request: LaunchSignupRequest): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/signups`, request, this.options);
  }

  /** Counts this browser once, however many times it opens the page. */
  registerVisit(): Observable<void> {
    if (this.wasCounted()) {
      return EMPTY;
    }
    return this.http
      .post<void>(`${this.apiUrl}/visits`, {}, this.options)
      .pipe(tap(() => this.markCounted()));
  }

  // Storage throws when the browser blocks it: the visit is then counted every time.
  private wasCounted(): boolean {
    try {
      return localStorage.getItem(VISITED_KEY) !== null;
    } catch {
      return false;
    }
  }

  private markCounted(): void {
    try {
      localStorage.setItem(VISITED_KEY, '1');
    } catch {
      // Nothing to keep.
    }
  }
}
