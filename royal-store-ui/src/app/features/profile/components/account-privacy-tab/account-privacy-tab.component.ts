import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { FloatLabelModule } from 'primeng/floatlabel';
import { PasswordModule } from 'primeng/password';
import { FormErrorComponent } from '@app/shared/components/form-fields/form-error/form-error.component';
import { HttpResponse } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { AccountService } from '../../services/account.service';
import { AccountFacade } from '../../facade/account.facade';
import { AccountActionService } from '../../services/account-action.service';

interface DeleteAccountFormControls {
  password: FormControl<string | null>;
  acknowledged: FormControl<boolean>;
}

/**
 * Tab `privacy` — account deletion goes to `api/account/deletion` (NgRx): it is scheduled for
 * 30 days later and signs the user out. The LGPD export downloads `api/account/data-export` at once:
 * a file, not state, so it skips the store.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-privacy-tab',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    FloatLabelModule,
    PasswordModule,
    FormErrorComponent,
  ],
  providers: [AccountActionService],
  templateUrl: './account-privacy-tab.component.html',
  styleUrl: './account-privacy-tab.component.scss',
})
export class AccountPrivacyTabComponent {
  private readonly accountService = inject(AccountService);
  private readonly facade = inject(AccountFacade);
  private readonly actions = inject(AccountActionService);

  protected readonly exporting = computed(() => this.actions.isPending('exportData'));
  protected readonly deleting = this.facade.pending('deleteAccount');

  protected readonly deleteDialogOpen = signal(false);
  protected readonly deleteForm = new FormGroup<DeleteAccountFormControls>({
    password: new FormControl(null, [Validators.required]),
    acknowledged: new FormControl(false, { nonNullable: true, validators: [Validators.requiredTrue] }),
  });

  protected readonly consequences = ['data', 'sales', 'subscription', 'team'];

  protected onExportData(): void {
    const download$ = this.accountService
      .exportMyData()
      .pipe(catchError(() => throwError(() => new Error('exportFailed'))));

    this.actions.run('exportData', download$, response => {
      saveFile(response);
      this.actions.toast('exportReady');
    });
  }

  protected openDeleteDialog(): void {
    this.deleteForm.reset({ password: null, acknowledged: false });
    this.deleteDialogOpen.set(true);
  }

  protected closeDeleteDialog(): void {
    if (!this.deleting()) {
      this.deleteDialogOpen.set(false);
    }
  }

  protected onConfirmDelete(): void {
    if (this.deleteForm.invalid) {
      this.deleteForm.markAllAsTouched();
      return;
    }

    // Success signs the user out (store effect), which leaves this page; a failure keeps the
    // dialog open so the password can be retyped.
    this.facade.requestDeletion(this.deleteForm.controls.password.value!);
  }
}

const FALLBACK_EXPORT_NAME = 'meus-dados.json';

/** Hands the downloaded file to the browser, under the name the API gave it. */
function saveFile(response: HttpResponse<Blob>): void {
  if (!response.body) {
    return;
  }

  const disposition = response.headers.get('Content-Disposition') ?? '';
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? FALLBACK_EXPORT_NAME;

  const url = URL.createObjectURL(response.body);
  const link = document.createElement('a');
  link.href = url;
  link.download = decodeURIComponent(name);
  link.click();
  URL.revokeObjectURL(url);
}
