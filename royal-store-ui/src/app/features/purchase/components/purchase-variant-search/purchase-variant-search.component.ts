import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { AutoCompleteCompleteEvent, AutoCompleteModule, AutoCompleteSelectEvent } from 'primeng/autocomplete';
import { PurchasableVariant } from '../../interfaces/purchase.interface';

/**
 * Finds a variant by name, SKU or barcode and reports the one picked. Presentational: the page searches
 * (debounced in the store) and adds the item; the box empties after each pick so the next one can be typed.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-variant-search',
  imports: [CurrencyPipe, DecimalPipe, FormsModule, TranslatePipe, AutoCompleteModule],
  templateUrl: './purchase-variant-search.component.html',
  styleUrl: './purchase-variant-search.component.scss',
})
export class PurchaseVariantSearchComponent {
  readonly results = input.required<PurchasableVariant[]>();
  readonly loading = input(false);
  readonly disabled = input(false);

  readonly search = output<string>();
  readonly pick = output<PurchasableVariant>();

  protected readonly term = signal<string | PurchasableVariant>('');

  protected onComplete(event: AutoCompleteCompleteEvent): void {
    this.search.emit(event.query ?? '');
  }

  protected onSelect(event: AutoCompleteSelectEvent): void {
    this.pick.emit(event.value as PurchasableVariant);
    this.term.set('');
  }
}
