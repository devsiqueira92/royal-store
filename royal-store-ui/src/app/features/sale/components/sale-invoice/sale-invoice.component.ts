import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SaleInvoice, SaleInvoiceStatus } from '../../interfaces/sale-details.interface';

type TagSeverity = 'success' | 'warn' | 'danger' | 'info';

const SEVERITY: Record<SaleInvoiceStatus, TagSeverity> = {
  Pending: 'warn',
  Processing: 'info',
  Authorized: 'success',
  Rejected: 'danger',
};

/** Where the sale's NFC-e stands: status, access key and DANFE, or why it has not been issued. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-invoice',
  imports: [ButtonModule, TagModule, TranslatePipe],
  templateUrl: './sale-invoice.component.html',
  styleUrl: './sale-invoice.component.scss',
})
export class SaleInvoiceComponent {
  readonly invoice = input.required<SaleInvoice>();
  readonly reissuing = input(false);
  /** The store has the fiscal module: without it nothing is issued, nor reissued. */
  readonly canIssue = input(true);

  /** Asks to issue a rejected NFC-e again, once the product's fiscal data was fixed. */
  readonly reissue = output<void>();

  protected readonly severity = computed(() => SEVERITY[this.invoice().status]);

  /** In blocks of four, as printed on the DANFE. */
  protected readonly accessKey = computed(() => this.invoice().accessKey?.match(/.{1,4}/g)?.join(' ') ?? null);
}
