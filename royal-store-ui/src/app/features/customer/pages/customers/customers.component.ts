import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { filter, map } from 'rxjs';
import { CustomerFacade } from '../../facade/customer.facade';
import { Customer } from '../../interfaces/customer.interface';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { CustomerFormComponent } from '../../components/customer-form/customer-form.component';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { CUSTOMER_PARAM } from '../../utils/customer-link.util';

@Component({
  imports: [
    CurrencyPipe,
    TableModule,
    ButtonModule,
    TranslatePipe,
    SwitchComponent,
  ],
  templateUrl: './customers.component.html',
  styleUrl: './customers.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomersComponent implements OnInit {
  private readonly customerFacade = inject(CustomerFacade);
  private readonly detailsSidebarService = inject(DetailsSidebarService);
  private readonly accountFacade = inject(AccountFacade);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly customers = toSignal(this.customerFacade.customers$, {
    initialValue: [] as Customer[],
  });

  protected readonly isLoading = toSignal(this.customerFacade.isLoading$, {
    initialValue: false,
  });

  /** Loyalty module off: no tier and no cashback columns. */
  protected readonly useLoyalty = this.accountFacade.useLoyalty;

  protected readonly columnCount = computed(() => (this.useLoyalty() ? 7 : 5));

  constructor() {
    // A link from another screen, a notification for one. The parameter leaves the URL once followed,
    // so the same link works again after the details are closed.
    this.route.queryParamMap
      .pipe(
        map(params => params.get(CUSTOMER_PARAM)),
        filter(id => !!id),
        takeUntilDestroyed(),
      )
      .subscribe(id => {
        this.openCustomer(id!);
        void this.router.navigate([], {
          relativeTo: this.route,
          replaceUrl: true,
        });
      });
  }

  ngOnInit(): void {
    this.customerFacade.loadCustomers();
  }

  protected createCustomer(): void {
    this.customerFacade.clearSelectedCustomer();
    this.detailsSidebarService.openDrawer(CustomerFormComponent, {
      title: 'customer.form.create',
      subtitle: 'customer.form.createSubtitle',
      mode: 'create',
    });
  }

  protected openCustomer(id: string): void {
    // The form shows whoever is selected: without this, the last customer until the new one arrives.
    this.customerFacade.clearSelectedCustomer();
    this.customerFacade.loadCustomer(id);
    // Loyalty module off: the form hides the cashback history, so it is not fetched.
    if (this.accountFacade.useLoyalty()) {
      this.customerFacade.loadCashbackHistory(id);
    }
    this.customerFacade.loadPurchaseHistory(id);
    this.detailsSidebarService.openDrawer(CustomerFormComponent, {
      title: 'customer.form.edit',
      subtitle: 'customer.form.subtitle',
      mode: 'edit',
    });
  }

  protected getInitials(name: string): string {
    return name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map(part => part.charAt(0).toUpperCase())
      .join('');
  }

  protected onActiveChange(customer: Customer, active: boolean): void {
    if (active === customer.isActive) {
      return;
    }

    if (active) {
      this.customerFacade.reactivateCustomer(customer.id);
    } else {
      this.customerFacade.deactivateCustomer(customer.id);
    }
  }

  ngOnDestroy(): void {
    this.detailsSidebarService.closeDrawer();
  }
}
