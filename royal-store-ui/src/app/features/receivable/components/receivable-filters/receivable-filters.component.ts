import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { ReceivableFilter, ReceivableFilterChip } from '../../interfaces/receivable.interface';

/** Status chips and the search box. Presentational: the page debounces and loads. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-receivable-filters',
  imports: [TranslatePipe, IconFieldModule, InputIconModule, InputTextModule],
  templateUrl: './receivable-filters.component.html',
  styleUrl: './receivable-filters.component.scss',
})
export class ReceivableFiltersComponent {
  readonly chips = input.required<ReceivableFilterChip[]>();
  readonly active = input.required<ReceivableFilter>();
  readonly search = input<string>('');

  readonly filterChange = output<ReceivableFilter>();
  readonly searchChange = output<string>();

  protected onSearch(event: Event): void {
    this.searchChange.emit((event.target as HTMLInputElement).value);
  }
}
