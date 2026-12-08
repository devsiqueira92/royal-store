import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { FiscalCodes } from '../interfaces/fiscal-code.interface';

export const FiscalCodeActions = createActionGroup({
  source: 'FiscalCode',
  events: {
    /** Loads the tables once; later calls are ignored while they are loaded or loading. */
    Load: emptyProps(),
    /** Loads them again, e.g. after the store changed its regime. */
    Reload: emptyProps(),
    'Load Success': props<{ codes: FiscalCodes }>(),
    'Load Failure': props<{ error: string }>(),
  },
});
