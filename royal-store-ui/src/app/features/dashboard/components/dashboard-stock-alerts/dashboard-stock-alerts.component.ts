import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { StockAlert } from '../../interfaces/sales-dashboard.interface';

/**
 * Variants at or below their minimum stock, most depleted first. Status colour always ships with an
 * icon and a label ("Esgotado" / "Baixo"), never alone. Presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-stock-alerts',
  imports: [DecimalPipe, RouterLink, TranslatePipe, SkeletonModule],
  template: `
    <section class="panel" aria-labelledby="stock-title">
      <header class="panel__head">
        <div>
          <h2 id="stock-title" class="panel__title">{{ 'dashboard.stock.title' | translate }}</h2>
          <p class="panel__subtitle">{{ 'dashboard.stock.subtitle' | translate }}</p>
        </div>
        <a class="panel__link" routerLink="/products">{{ 'dashboard.stock.viewProducts' | translate }}</a>
      </header>

      @if (!alerts()) {
        <p-skeleton width="100%" height="10rem" />
      } @else if (!alerts()!.length) {
        <p class="panel__empty">
          <i class="pi pi-check-circle" aria-hidden="true"></i>
          {{ 'dashboard.stock.allGood' | translate }}
        </p>
      } @else {
        <ul class="alerts">
          @for (alert of alerts(); track alert.variantId) {
            <li class="alerts__row" [attr.data-status]="alert.status">
              <i
                [class]="alert.status === 'outOfStock' ? 'pi pi-exclamation-triangle' : 'pi pi-exclamation-circle'"
                aria-hidden="true"
              ></i>
              <span class="alerts__name">
                {{ alert.productName }}
                @if (alert.variantLabel) {
                  <span class="alerts__variant">{{ alert.variantLabel }}</span>
                }
              </span>
              <span class="alerts__status">{{ 'dashboard.stock.' + alert.status | translate }}</span>
              <span class="alerts__qty">
                {{ alert.quantity | number: '1.0-2' }}
                <span>/ {{ alert.minQuantity | number: '1.0-2' }}</span>
              </span>
            </li>
          }
        </ul>
      }
    </section>
  `,
  styleUrl: './dashboard-stock-alerts.component.scss',
})
export class DashboardStockAlertsComponent {
  readonly alerts = input<readonly StockAlert[] | null>(null);
}
