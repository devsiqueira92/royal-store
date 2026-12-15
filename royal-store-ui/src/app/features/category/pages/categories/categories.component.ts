import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { CategoryFacade } from '../../facade/category.facade';
import {
  CategoryCardComponent,
  CategoryCardItem,
} from '../../components/category-card/category-card.component';
import { CATEGORY_COLOR_PALETTE } from '../../constants/category-colors.constant';

/** Placeholder cards shown on the first load only. */
const SKELETON_CARDS = [1, 2, 3, 4, 5, 6];

/** Lowercase, accent-free text for the name filter. */
const normalize = (value: string): string =>
  value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim();

@Component({
  imports: [
    TranslatePipe,
    RouterOutlet,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SkeletonModule,
    CategoryCardComponent,
  ],
  templateUrl: './categories.component.html',
  styleUrl: './categories.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoriesComponent implements OnInit, OnDestroy {
  private readonly categoryFacade = inject(CategoryFacade);
  /** The cards open the edit drawer; it must not outlive the page. */
  private readonly detailsSidebarService = inject(DetailsSidebarService);

  private readonly categories = toSignal(this.categoryFacade.categories$, {
    initialValue: [],
  });
  private readonly isLoading = toSignal(this.categoryFacade.isLoading$, {
    initialValue: false,
  });

  protected readonly skeletonCards = SKELETON_CARDS;
  protected readonly query = signal('');

  protected readonly cards = computed<CategoryCardItem[]>(() =>
    this.categories().map((category, index) => ({
      id: category.id,
      name: category.name,
      description: category.description,
      productCount: category.productCount,
      color:
        category.color ??
        CATEGORY_COLOR_PALETTE[index % CATEGORY_COLOR_PALETTE.length],
    })),
  );

  protected readonly visibleCards = computed(() => {
    const term = normalize(this.query());
    return term
      ? this.cards().filter(card => normalize(card.name).includes(term))
      : this.cards();
  });

  protected readonly total = computed(() => this.cards().length);

  /** Saving or deleting also flags loading: only an empty list waits on skeletons. */
  protected readonly showSkeleton = computed(
    () => this.isLoading() && this.total() === 0,
  );

  ngOnInit(): void {
    this.categoryFacade.loadCategories();
  }

  protected onSearch(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected clearSearch(): void {
    this.query.set('');
  }

  ngOnDestroy(): void {
    this.detailsSidebarService.closeDrawer();
  }
}
