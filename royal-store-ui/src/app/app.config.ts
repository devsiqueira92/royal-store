import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
  LOCALE_ID,
  DEFAULT_CURRENCY_CODE,
} from '@angular/core';
import { registerLocaleData } from '@angular/common';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { providePrimeNG } from 'primeng/config';
import { AxiusPreset } from './core/theme/axius-preset';
import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import localeEn from '@angular/common/locales/en';
import { errorInterceptor } from './shared/interceptors/error.interceptor';
import { ConfirmationService, MessageService } from 'primeng/api';
import { DialogService, DynamicDialogRef } from 'primeng/dynamicdialog';
import { provideStore, Store } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { AuthActions } from './core/auth/store/auth.actions';
import { authFeature } from './core/auth/store/auth.reducer';
import { authStore } from './core/auth/store/auth.store';
import { authInterceptor } from './core/auth/interceptor/auth.interceptor';
import { sellerFeature } from './features/seller/store/seller.reducer';
import { sellerStore } from './features/seller/store/seller.store';
import { productFeature } from './features/product/store/product.reducer';
import { productStore } from './features/product/store/product.store';
import { categoryFeature } from './features/category/store/category.reducer';
import { categoryStore } from './features/category/store/category.store';
import { permissionFeature } from './features/permission/store/permission.reducer';
import { permissionStore } from './features/permission/store/permission.store';
import { userFeature } from './features/user/store/user.reducer';
import { userStore } from './features/user/store/user.store';
import { saleFeature } from './features/sale/store/sale.reducer';
import { saleStore } from './features/sale/store/sale.store';
import { ibptTaxFeature } from './core/ibpt-tax/store/ibpt-tax.reducer';
import { ibptTaxStore } from './core/ibpt-tax/store/ibpt-tax.store';
import { taxProfileTemplateFeature } from './core/tax-profile-template/store/tax-profile-template.reducer';
import { taxProfileTemplateStore } from './core/tax-profile-template/store/tax-profile-template.store';
import { unitMeasureOptionFeature } from './core/unit-measure-option/store/unit-measure-option.reducer';
import { unitMeasureOptionStore } from './core/unit-measure-option/store/unit-measure-option.store';
import { customerFeature } from './features/customer/store/customer.reducer';
import { customerStore } from './features/customer/store/customer.store';
import { loyaltyTierFeature } from './core/loyalty-tier/store/loyalty-tier.reducer';
import { loyaltyTierStore } from './core/loyalty-tier/store/loyalty-tier.store';
import { originOptionFeature } from './core/origin-option/store/origin-option.reducer';
import { originOptionStore } from './core/origin-option/store/origin-option.store';
import { fiscalCodeFeature } from './core/fiscal-code/store/fiscal-code.reducer';
import { fiscalCodeStore } from './core/fiscal-code/store/fiscal-code.store';
import { paymentMethodFeature } from './features/payment-method/store/payment-method.reducer';
import { paymentMethodStore } from './features/payment-method/store/payment-method.store';
import { cashShiftFeature } from './features/cash-shift/store/cash-shift.reducer';
import { cashShiftStore } from './features/cash-shift/store/cash-shift.store';
import { currentSellerFeature } from './core/current-seller/store/current-seller.reducer';
import { currentSellerStore } from './core/current-seller/store/current-seller.store';
import { supplierFeature } from './features/supplier/store/supplier.reducer';
import { supplierStore } from './features/supplier/store/supplier.store';
import { expenseFeature } from './features/expense/store/expense.reducer';
import { expenseStore } from './features/expense/store/expense.store';
import { receivableFeature } from './features/receivable/store/receivable.reducer';
import { receivableStore } from './features/receivable/store/receivable.store';
import { purchaseFeature } from './features/purchase/store/purchase.reducer';
import { purchaseStore } from './features/purchase/store/purchase.store';
import { stockMovementFeature } from './features/product/store/stock-movement.reducer';
import { stockMovementStore } from './features/product/store/stock-movement.store';
import { priceListFeature } from './features/price-list/store/price-list.reducer';
import { priceListStore } from './features/price-list/store/price-list.store';
import { costCompositionFeature } from './features/cost-composition/store/cost-composition.reducer';
import { costCompositionStore } from './features/cost-composition/store/cost-composition.store';
import { labelFeature } from './features/product/store/label.reducer';
import { labelStore } from './features/product/store/label.store';
import { accountFeature } from './features/profile/store/account.reducer';
import { accountStore } from './features/profile/store/account.store';
import { subscriptionFeature } from './features/profile/store/subscription.reducer';
import { subscriptionStore } from './features/profile/store/subscription.store';
import { dashboardFeature } from './features/dashboard/store/dashboard.reducer';
import { dashboardStore } from './features/dashboard/store/dashboard.store';
import { notificationFeature } from './features/notification/store/notification.reducer';
import { notificationStore } from './features/notification/store/notification.store';
import { ibsCbsFeature } from './features/ibs-cbs/store/ibs-cbs.reducer';
import { ibsCbsStore } from './features/ibs-cbs/store/ibs-cbs.store';
import { fiscalIssuerFeature } from './features/fiscal-issuer/store/fiscal-issuer.reducer';
import { fiscalIssuerStore } from './features/fiscal-issuer/store/fiscal-issuer.store';

registerLocaleData(localeEn);

export const appConfig: ApplicationConfig = {
  providers: [
    providePrimeNG({
      theme: {
        preset: AxiusPreset,
        options: {
          darkModeSelector: '.app-dark',
        },
      },
    }),
    provideTranslateService({
      loader: provideTranslateHttpLoader({
        prefix: './assets/i18n/',
        suffix: '.json',
      }),
      fallbackLang: 'pt',
      lang: 'pt',
    }),
    provideHttpClient(withInterceptors([errorInterceptor, authInterceptor])),
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(routes),
    provideStore({
      [authFeature.name]: authFeature.reducer,
      [sellerFeature.name]: sellerFeature.reducer,
      [productFeature.name]: productFeature.reducer,
      [categoryFeature.name]: categoryFeature.reducer,
      [permissionFeature.name]: permissionFeature.reducer,
      [userFeature.name]: userFeature.reducer,
      [ibptTaxFeature.name]: ibptTaxFeature.reducer,
      [saleFeature.name]: saleFeature.reducer,
      [taxProfileTemplateFeature.name]: taxProfileTemplateFeature.reducer,
      [unitMeasureOptionFeature.name]: unitMeasureOptionFeature.reducer,
      [customerFeature.name]: customerFeature.reducer,
      [loyaltyTierFeature.name]: loyaltyTierFeature.reducer,
      [originOptionFeature.name]: originOptionFeature.reducer,
      [paymentMethodFeature.name]: paymentMethodFeature.reducer,
      [cashShiftFeature.name]: cashShiftFeature.reducer,
      [currentSellerFeature.name]: currentSellerFeature.reducer,
      [supplierFeature.name]: supplierFeature.reducer,
      [expenseFeature.name]: expenseFeature.reducer,
      [receivableFeature.name]: receivableFeature.reducer,
      [purchaseFeature.name]: purchaseFeature.reducer,
      [stockMovementFeature.name]: stockMovementFeature.reducer,
      [priceListFeature.name]: priceListFeature.reducer,
      [costCompositionFeature.name]: costCompositionFeature.reducer,
      [labelFeature.name]: labelFeature.reducer,
      [accountFeature.name]: accountFeature.reducer,
      [subscriptionFeature.name]: subscriptionFeature.reducer,
      [dashboardFeature.name]: dashboardFeature.reducer,
      [notificationFeature.name]: notificationFeature.reducer,
      [ibsCbsFeature.name]: ibsCbsFeature.reducer,
      [fiscalIssuerFeature.name]: fiscalIssuerFeature.reducer,
      [fiscalCodeFeature.name]: fiscalCodeFeature.reducer,
    }),
    provideEffects(
      authStore,
      sellerStore,
      productStore,
      categoryStore,
      permissionStore,
      userStore,
      ibptTaxStore,
      saleStore,
      taxProfileTemplateStore,
      unitMeasureOptionStore,
      customerStore,
      loyaltyTierStore,
      originOptionStore,
      fiscalCodeStore,
      paymentMethodStore,
      cashShiftStore,
      currentSellerStore,
      supplierStore,
      expenseStore,
      receivableStore,
      purchaseStore,
      stockMovementStore,
      priceListStore,
      costCompositionStore,
      labelStore,
      accountStore,
      subscriptionStore,
      dashboardStore,
      notificationStore,
      ibsCbsStore,
      fiscalIssuerStore,
    ),
    provideAppInitializer(() => {
      inject(Store).dispatch(AuthActions.checkAuthProfile());
    }),
    { provide: LOCALE_ID, useValue: 'en-US' },
    // Every `| currency` without an explicit code shows Brazilian reais (R$), not dollars.
    { provide: DEFAULT_CURRENCY_CODE, useValue: 'BRL' },
    DialogService,
    DynamicDialogRef,
    MessageService,
    ConfirmationService,
  ],
};
