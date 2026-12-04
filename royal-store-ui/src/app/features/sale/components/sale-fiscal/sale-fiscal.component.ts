import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SaleItemDetails } from '../../interfaces/sale-item-details.interface';

interface FiscalColumn {
  key: keyof SaleItemDetails;
  isRate: boolean;
}

const COLUMNS: readonly FiscalColumn[] = [
  ...(['origin', 'ncm', 'cest', 'cfop', 'icmsCst', 'pisCofinsCst', 'ivaCst', 'classTrib'] as const).map(key => ({
    key,
    isRate: false,
  })),
  ...(['nationalRate', 'federalRate', 'importedFederalRate', 'stateRate', 'municipalRate'] as const).map(key => ({
    key,
    isRate: true,
  })),
];

/** Tax classification of each item, for the accountant: only the columns some item has filled in. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-fiscal',
  imports: [TranslatePipe],
  templateUrl: './sale-fiscal.component.html',
  styleUrl: './sale-fiscal.component.scss',
})
export class SaleFiscalComponent {
  readonly items = input.required<SaleItemDetails[]>();

  protected readonly columns = computed(() =>
    COLUMNS.filter(({ key }) => this.items().some(item => item[key] !== null && item[key] !== '')),
  );
}
