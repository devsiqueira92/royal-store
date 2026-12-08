import { Routes } from '@angular/router';
import { AdminLayoutComponent } from './core/layout/components/admin-layout/admin-layout.component';
import { authGuard } from './core/auth/guards/auth.guard';
import { featureFlagGuard } from './core/feature-flags/feature-flag.guard';
import { onboardingGuard, onboardingPendingGuard } from './features/onboarding/guards/onboarding.guard';

export const routes: Routes = [
  // Public marketing page. `pathMatch: 'full'` keeps it on the root URL only,
  // so every other path still falls through to the authenticated shell below.
  {
    path: 'homepage',
    pathMatch: 'full',
    data: { seo: { title: 'landing.meta.title', description: 'landing.meta.description' } },
    loadChildren: () => import('./features/landing/landing.routes').then((m) => m.LANDING_ROUTES),
  },
  // Public sign-up of stores interested in the launch. The deploy also serves this path (deploy-pages.yml).
  {
    path: 'lancamento',
    data: { seo: { title: 'launch.meta.title', description: 'launch.meta.description' } },
    loadChildren: () => import('./features/launch/launch.routes').then((m) => m.LAUNCH_ROUTES),
  },
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },
  // Initial setup: full screen, outside the admin shell. Only while the user has no saved preferences.
  {
    path: 'onboarding',
    canActivate: [authGuard, onboardingPendingGuard],
    loadChildren: () =>
      import('./features/onboarding/onboarding.routes').then((m) => m.ONBOARDING_ROUTES),
  },
  {
    path: '',
    component: AdminLayoutComponent,
    // Signed out → homepage; signed in without preferences yet → the initial setup.
    canActivate: [authGuard, onboardingGuard],
    children: [
      // Default screen of the authenticated area. It lives here instead of a
      // `router.navigate` in the layout constructor, so deep links and the back
      // button keep working.
      { path: '', redirectTo: 'products', pathMatch: 'full' },
      {
        path: 'dashboard',
        loadChildren: () =>
          import('./features/dashboard/dashboard.routes').then((m) => m.DASHBOARD_ROUTES),
      },
      {
        path: 'products',
        loadChildren: () =>
          import('./features/product/product.routes').then((m) => m.PRODUCT_ROUTES),
      },
      {
        path: 'categories',
        loadChildren: () =>
          import('./features/category/category.routes').then((m) => m.CATEGORY_ROUTES),
      },
      {
        path: 'sellers',
        canMatch: [featureFlagGuard('sellers')],
        loadChildren: () => import('./features/seller/seller.routes').then((m) => m.SELLER_ROUTES),
      },
      {
        path: 'customers',
        loadChildren: () =>
          import('./features/customer/customer.routes').then((m) => m.CUSTOMER_ROUTES),
      },
      {
        path: 'sales',
        loadChildren: () => import('./features/sale/sale.routes').then((m) => m.SALE_ROUTES),
      },
      {
        path: 'expenses',
        loadChildren: () =>
          import('./features/expense/expense.routes').then((m) => m.EXPENSE_ROUTES),
      },
      {
        path: 'pricing',
        loadChildren: () =>
          import('./features/pricing/pricing.routes').then((m) => m.PRICING_ROUTES),
      },
      {
        path: 'price-lists',
        loadChildren: () =>
          import('./features/price-list/price-list.routes').then((m) => m.PRICE_LIST_ROUTES),
      },
      {
        path: 'cost-compositions',
        loadChildren: () =>
          import('./features/cost-composition/cost-composition.routes').then(
            (m) => m.COST_COMPOSITION_ROUTES,
          ),
      },
      {
        path: 'cash-shift',
        loadChildren: () =>
          import('./features/cash-shift/cash-shift.routes').then((m) => m.CASH_SHIFT_ROUTES),
      },
      {
        path: 'payment-methods',
        loadChildren: () =>
          import('./features/payment-method/payment-method.routes').then(
            (m) => m.PAYMENT_METHOD_ROUTES,
          ),
      },
      {
        path: 'loyalty',
        loadChildren: () =>
          import('./features/loyalty/loyalty.routes').then((m) => m.LOYALTY_ROUTES),
      },
      {
        path: 'profile',
        loadChildren: () =>
          import('./features/profile/profile.routes').then((m) => m.PROFILE_ROUTES),
      },
      {
        path: 'suppliers',
        loadChildren: () =>
          import('./features/supplier/supplier.routes').then((m) => m.SUPPLIER_ROUTES),
      },
      {
        path: 'tax-profile-templates',
        loadChildren: () =>
          import('./features/tax-profile-template/tax-profile-template.routes').then(
            (m) => m.TAX_PROFILE_TEMPLATE_ROUTES,
          ),
      },
      {
        path: 'ibs-cbs-rules',
        canMatch: [featureFlagGuard('fiscal')],
        loadChildren: () =>
          import('./features/ibs-cbs/ibs-cbs.routes').then((m) => m.IBS_CBS_ROUTES),
      },
      {
        path: 'fiscal-issuer',
        canMatch: [featureFlagGuard('fiscal')],
        loadChildren: () =>
          import('./features/fiscal-issuer/fiscal-issuer.routes').then((m) => m.FISCAL_ISSUER_ROUTES),
      },
      //   {
      //     path: '',
      //     redirectTo: 'dashboard',
      //     pathMatch: 'full',
      //   },
      //   {
      //     path: 'dashboard',
      //     loadComponent: () =>
      //       import('./features/dashboard/dashboard.component').then(
      //         m => m.DashboardComponent,
      //       ),
      //   },
      //   {
      //     path: 'customers',
      //     loadComponent: () =>
      //       import('./features/customers/customers.component').then(
      //         m => m.CustomersComponent,
      //       ),
      //   },
    ],
  },

  // Rota de fallback (404 ou redirecionamento)
  { path: '**', redirectTo: 'homepage' },
];
