import { Routes } from '@angular/router';
import { PurchasesComponent } from './pages/purchases/purchases.component';

export const PURCHASE_ROUTES: Routes = [
  { path: '', component: PurchasesComponent },
  {
    path: 'new',
    loadComponent: () =>
      import('./pages/purchase-editor/purchase-editor.component').then(m => m.PurchaseEditorComponent),
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./pages/purchase-editor/purchase-editor.component').then(m => m.PurchaseEditorComponent),
  },
];
