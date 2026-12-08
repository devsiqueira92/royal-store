import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { SaveFiscalIssuerRequest } from '../interfaces/fiscal-issuer.interface';
import { FiscalIssuerActions } from '../store/fiscal-issuer.actions';
import { selectIsLoaded, selectIsLoading, selectIsSaving, selectIssuer } from '../store/fiscal-issuer.selectors';

@Injectable({ providedIn: 'root' })
export class FiscalIssuerFacade {
  private readonly store = inject(Store);

  readonly issuer = this.store.selectSignal(selectIssuer);
  readonly isLoaded = this.store.selectSignal(selectIsLoaded);
  readonly isLoading = this.store.selectSignal(selectIsLoading);
  readonly isSaving = this.store.selectSignal(selectIsSaving);

  readonly saved$ = inject(Actions).pipe(ofType(FiscalIssuerActions.saveSuccess));

  load(): void {
    this.store.dispatch(FiscalIssuerActions.load());
  }

  save(request: SaveFiscalIssuerRequest): void {
    this.store.dispatch(FiscalIssuerActions.save({ request }));
  }
}
