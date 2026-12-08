import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { FiscalIssuer, SaveFiscalIssuerRequest } from '../interfaces/fiscal-issuer.interface';

export const FiscalIssuerActions = createActionGroup({
  source: 'FiscalIssuer',
  events: {
    Load: emptyProps(),
    'Load Success': props<{ issuer: FiscalIssuer | null }>(),
    'Load Failure': emptyProps(),
    Save: props<{ request: SaveFiscalIssuerRequest }>(),
    'Save Success': props<{ issuer: FiscalIssuer }>(),
    'Save Failure': emptyProps(),
  },
});
