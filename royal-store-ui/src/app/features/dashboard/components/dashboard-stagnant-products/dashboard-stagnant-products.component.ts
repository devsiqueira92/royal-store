import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { stagnantProductsLink } from '@app/features/product/utils/product-link.util';
import { StagnantProducts } from '../../interfaces/home.interface';

/** Products with stock on hand and no recent sale, the ones tying up the most money first. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-stagnant-products',
  imports: [CurrencyPipe, DecimalPipe, RouterLink, TranslatePipe, ButtonModule, SkeletonModule],
  templateUrl: './dashboard-stagnant-products.component.html',
  styleUrl: './dashboard-stagnant-products.component.scss',
})
export class DashboardStagnantProductsComponent {
  readonly stagnant = input<StagnantProducts | null>(null);
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly retry = output<void>();

  /** Opens the products list with the stagnant card on. */
  protected readonly productsLink = stagnantProductsLink;
}
