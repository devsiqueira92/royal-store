import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { finalize, Observable } from 'rxjs';
import { NotificationService } from '@app/shared/services/notification.service';
import { AccountAction } from '../interfaces/user-account.interface';

export type AccountConfirmKey = 'disableTwoFactor' | 'endOtherSessions' | 'removeAddon' | 'cancelSubscription';
export type AccountToastSeverity = 'success' | 'warn';

/**
 * Per-tab action helper: pending set, success/error toasts and confirmations.
 *
 * Not root-provided: each tab lists it in its own `providers`, so the pending
 * set and subscriptions live and die with that tab. `ConfirmationService`
 * resolves from `AccountComponent`, which hosts `<p-confirmdialog key="account">`.
 */
@Injectable()
export class AccountActionService {
  private readonly notification = inject(NotificationService);
  private readonly translate = inject(TranslateService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly pending = signal<ReadonlySet<AccountAction>>(new Set());

  isPending(action: AccountAction): boolean {
    return this.pending().has(action);
  }

  run<T>(action: AccountAction, source: Observable<T>, onSuccess: (value: T) => void): void {
    this.pending.update(set => new Set(set).add(action));
    source
      .pipe(
        finalize(() =>
          this.pending.update(set => {
            const next = new Set(set);
            next.delete(action);
            return next;
          }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: onSuccess,
        error: (error: Error) =>
          this.notification.error({
            summary: this.translate.instant('account.toasts.error.summary'),
            detail: this.translate.instant(`account.toasts.error.${error.message}`),
          }),
      });
  }

  /** Loads the tab's slice, unsubscribing when the tab is destroyed. */
  load<T>(source: Observable<T>, onLoad: (value: T) => void): void {
    source.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(onLoad);
  }

  confirm(key: AccountConfirmKey, accept: () => void, params?: Record<string, unknown>): void {
    this.confirmation.confirm({
      key: 'account',
      header: this.translate.instant(`account.confirm.${key}.header`),
      message: this.translate.instant(`account.confirm.${key}.message`, params),
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: this.translate.instant(`account.confirm.${key}.accept`),
      rejectLabel: this.translate.instant('account.actions.cancel'),
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept,
    });
  }

  toast(key: string, severity: AccountToastSeverity = 'success', params?: Record<string, unknown>): void {
    this.notification[severity]({
      summary: this.translate.instant(`account.toasts.${key}.summary`),
      detail: this.translate.instant(`account.toasts.${key}.detail`, params),
    });
  }
}
