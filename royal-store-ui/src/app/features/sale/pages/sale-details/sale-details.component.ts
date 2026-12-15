import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { BillingAccessService } from '@app/core/billing-access/billing-access.service';
import { map } from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { NotificationService } from '@app/shared/services/notification.service';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { SkeletonModule } from 'primeng/skeleton';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { SaleFacade } from '../../facade/sale.facade';
import { SaleDetails } from '../../interfaces/sale-details.interface';
import { SaleTotalsComponent } from '../../components/sale-totals/sale-totals.component';
import { SalePaymentFeesComponent } from '../../components/sale-payment-fees/sale-payment-fees.component';
import { SalePaymentsComponent } from '../../components/sale-payments/sale-payments.component';
import { SalePartiesComponent } from '../../components/sale-parties/sale-parties.component';
import { SaleInvoiceComponent } from '../../components/sale-invoice/sale-invoice.component';
import { SaleItemsComponent } from '../../components/sale-items/sale-items.component';
import { SaleFiscalComponent } from '../../components/sale-fiscal/sale-fiscal.component';
import { FiscalReceiptPreviewComponent } from '../../components/fiscal-receipt-preview/fiscal-receipt-preview.component';
import { DetailLayoutComponent } from '@app/shared/components/layouts/detail-layout/detail-layout.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    TranslatePipe,
    ButtonModule,
    DialogModule,
    SkeletonModule,
    SaleTotalsComponent,
    SalePaymentFeesComponent,
    SalePaymentsComponent,
    SalePartiesComponent,
    SaleInvoiceComponent,
    SaleItemsComponent,
    SaleFiscalComponent,
    FiscalReceiptPreviewComponent,
    DetailLayoutComponent,
    ButtonComponent,
  ],
  templateUrl: './sale-details.component.html',
  styleUrl: './sale-details.component.scss',
})
export class SaleDetailsComponent {
  private readonly saleFacade = inject(SaleFacade);
  private readonly route = inject(ActivatedRoute);
  private readonly notificationService = inject(NotificationService);
  private readonly translate = inject(TranslateService);

  protected readonly fiscalEnabled = inject(FEATURE_FLAGS).fiscal;
  /** Past NFC-e stay visible; issuing again needs the fiscal module. */
  protected readonly fiscalIssuing = inject(BillingAccessService).fiscalIssuing;
  protected readonly isReissuingInvoice = this.saleFacade.isReissuingInvoice;

  protected readonly showReceiptPreview = signal(false);

  // paramMap instead of snapshot: the component is reused when navigating between ids.
  private readonly routeSaleId = toSignal(
    this.route.paramMap.pipe(map(params => params.get('id'))),
    { initialValue: this.route.snapshot.paramMap.get('id') },
  );

  protected readonly saleDetails = toSignal(this.saleFacade.saleDetails$, {
    initialValue: null as SaleDetails | null,
  });
  private readonly isLoading = toSignal(
    this.saleFacade.isLoadingSaleDetails$,
    { initialValue: false },
  );

  protected readonly sale = computed(() => {
    const routeSaleId = this.routeSaleId();
    const saleDetails = this.saleDetails();
    return saleDetails?.id === routeSaleId ? saleDetails : null;
  });

  protected readonly reference = computed(
    () => this.routeSaleId()?.slice(-5) ?? '',
  );

  protected readonly isPickup = computed(
    () => this.sale()?.fulfillmentMode.toLowerCase() === 'pickup',
  );

  /** Set once the request went out: before that, "not loading" does not mean it failed. */
  private readonly requestedId = signal<string | null>(null);
  protected readonly failed = computed(
    () =>
      this.requestedId() === this.routeSaleId() &&
      !this.isLoading() &&
      !this.sale(),
  );

  constructor() {
    this.saleFacade.invoiceReissued$.pipe(takeUntilDestroyed()).subscribe(() =>
      this.notificationService.success({ detail: this.translate.instant('sale.details.invoice.reissued') }),
    );

    effect(() => {
      this.routeSaleId();
      untracked(() => this.load());
    });
  }

  protected load(): void {
    const id = this.routeSaleId();
    if (id) {
      this.saleFacade.loadSaleDetails(id);
      this.requestedId.set(id);
    }
  }

  protected reissueInvoice(): void {
    const id = this.sale()?.id;
    if (id) {
      this.saleFacade.reissueInvoice(id);
    }
  }

  protected closeReceiptPreview(): void {
    this.showReceiptPreview.set(false);
  }
}
