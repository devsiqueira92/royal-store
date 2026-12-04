import { createActionGroup, emptyProps, props } from '@ngrx/store';
import {
  IbsCbsClassification,
  IbsCbsCst,
  IbsCbsRule,
  IbsCbsRuleRequest,
} from '../interfaces/ibs-cbs.interface';

export const IbsCbsActions = createActionGroup({
  source: 'IbsCbs',
  events: {
    Load: emptyProps(),
    'Load Success': props<{
      csts: IbsCbsCst[];
      classifications: IbsCbsClassification[];
      rules: IbsCbsRule[];
    }>(),
    'Load Failure': emptyProps(),
    /** Null opens a blank form. */
    'Select Rule': props<{ rule: IbsCbsRule | null }>(),
    /** Without `id` it creates. */
    'Save Rule': props<{ id: string | null; request: IbsCbsRuleRequest }>(),
    'Save Rule Success': props<{ rule: IbsCbsRule }>(),
    'Save Rule Failure': emptyProps(),
    'Delete Rule': props<{ id: string }>(),
    'Delete Rule Success': props<{ id: string }>(),
    'Delete Rule Failure': emptyProps(),
  },
});
