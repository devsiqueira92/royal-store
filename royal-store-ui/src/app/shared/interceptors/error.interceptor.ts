import { inject, Injector } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { catchError, throwError } from 'rxjs';
import { NotificationService } from '../services/notification.service';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { BillingAccessService } from '@app/core/billing-access/billing-access.service';
import { READ_ONLY_ERROR_CODE } from '@app/core/billing-access/billing-access.interface';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const messageService = inject(NotificationService);
  const router = inject(Router);
  // Resolved only on a 402: TranslateService loads its files through HttpClient, so injecting it (or a service
  // that uses HttpClient) here would be circular while the translations load.
  const injector = inject(Injector);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // The store is read-only for lack of payment: the banner explains it on every screen, even when the caller
      // handles its own errors.
      const readOnly = error.status === 402 && error.error?.code === READ_ONLY_ERROR_CODE;
      if (readOnly) {
        injector.get(BillingAccessService).markReadOnly();
      }

      if (req.context.get(BYPASS_GLOBAL_ERROR)) {
        return throwError(() => error);
      }

      switch (error.status) {
        case 402: {
          const translate = injector.get(TranslateService);
          messageService.warn({
            summary: translate.instant('billingAccess.refused.title'),
            detail: translate.instant(readOnly ? 'billingAccess.refused.description' : 'billingAccess.refused.generic'),
          });
          break;
        }
        case 401:
          router.navigate(['/auth/login']);
          break;
        case 403:
          messageService.error({
            summary: 'Forbidden',
            detail: 'You do not have permission to perform this action.',
          });
          break;
        case 0:
          messageService.error({
            summary: 'Network Error',
            detail: 'Unable to reach the server. Check your connection.',
          });
          break;
        default:
          messageService.error({
            summary: 'Error',
            detail: error.error?.message ?? 'An unexpected error occurred.',
          });
      }

      return throwError(() => error);
    }),
  );
};
