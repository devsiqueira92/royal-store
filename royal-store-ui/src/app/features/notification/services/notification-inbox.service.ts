import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { CursorPage, CursorPageParams } from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';
import { AppNotification } from '../interfaces/app-notification.interface';

/** `api/notifications`: the signed-in user's inbox. Not the toasts, which are `NotificationService`. */
@Injectable({ providedIn: 'root' })
export class NotificationInboxService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/notifications`;

  getPage(page?: CursorPageParams): Observable<CursorPage<AppNotification>> {
    return this.http.get<CursorPage<AppNotification>>(this.apiUrl, {
      params: withCursorPageParams(new HttpParams(), page),
    });
  }

  /** Asked in the background: a failure is not the user's problem, so no toast and no redirect. */
  getUnreadCount(): Observable<number> {
    return this.http
      .get<{ count: number }>(`${this.apiUrl}/unread-count`, {
        context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true),
      })
      .pipe(map(({ count }) => count));
  }

  markAsRead(id: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/read`, {});
  }

  /** `upTo`: `createdAt` of the newest one on screen, exactly as the API sent it. */
  markAllAsRead(upTo: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/read`, { upTo });
  }
}
