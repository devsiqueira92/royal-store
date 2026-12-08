import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { FiscalCodeActions } from '../store/fiscal-code.actions';
import { selectCodes, selectIsLoading } from '../store/fiscal-code.selectors';

@Injectable({
  providedIn: 'root',
})
export class FiscalCodeFacade {
  private readonly store = inject(Store);

  readonly codes = this.store.selectSignal(selectCodes);
  readonly isLoading = this.store.selectSignal(selectIsLoading);

  load(): void {
    this.store.dispatch(FiscalCodeActions.load());
  }

  reload(): void {
    this.store.dispatch(FiscalCodeActions.reload());
  }
}
