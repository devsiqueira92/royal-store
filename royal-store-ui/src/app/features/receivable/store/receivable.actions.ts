import { createActionGroup, emptyProps, props } from '@ngrx/store';
import {
  Receivable,
  ReceivablePage,
  ReceivableQuery,
  ReceiveReceivableRequest,
} from '../interfaces/receivable.interface';

export const ReceivableActions = createActionGroup({
  source: 'Receivable',
  events: {
    /** The reducer keeps the query, so a write reloads the page on screen. */
    'Load Page': props<{ query: ReceivableQuery }>(),
    'Load Page Success': props<{ page: ReceivablePage }>(),
    'Load Page Failure': props<{ error: string }>(),

    /** The installment the receipt drawer is about. */
    'Select Receivable': props<{ receivable: Receivable }>(),
    'Clear Selected Receivable': emptyProps(),

    'Receive': props<{ id: string; request: ReceiveReceivableRequest }>(),
    'Receive Success': props<{ id: string }>(),
    'Receive Failure': props<{ error: string }>(),

    'Reverse': props<{ id: string }>(),
    'Reverse Success': props<{ id: string }>(),
    'Reverse Failure': props<{ error: string }>(),
  },
});
