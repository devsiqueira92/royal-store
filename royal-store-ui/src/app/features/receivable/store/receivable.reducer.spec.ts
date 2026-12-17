import { ReceivablePage, ReceivableQuery } from '../interfaces/receivable.interface';
import { ReceivableActions } from './receivable.actions';
import { initialReceivableState, receivableFeature } from './receivable.reducer';

const reducer = receivableFeature.reducer;

const query: ReceivableQuery = { filter: 'overdue', search: null, page: 2, pageSize: 25 };
const page: ReceivablePage = {
  items: [],
  totalCount: 30,
  page: 2,
  pageSize: 25,
  summary: {
    overdueAmount: 100,
    overdueCount: 1,
    pendingAmount: 0,
    pendingCount: 0,
    scheduledAmount: 0,
    scheduledCount: 0,
    receivedThisMonthAmount: 0,
    receivedThisMonthCount: 0,
  },
};

describe('receivable reducer', () => {
  it('keeps the query it loads, so a write reloads the same page', () => {
    const loading = reducer(initialReceivableState, ReceivableActions.loadPage({ query }));
    expect(loading.query).toEqual(query);
    expect(loading.isLoading).toBe(true);

    const loaded = reducer(loading, ReceivableActions.loadPageSuccess({ page }));
    expect(loaded.page).toBe(page);
    expect(loaded.isLoading).toBe(false);
  });

  it('tracks a receipt apart from the list loading', () => {
    const saving = reducer(
      initialReceivableState,
      ReceivableActions.receive({
        id: 'r1',
        request: { receivedOn: '2026-12-15', amount: 10, financialAccountId: 'a1', notes: null },
      }),
    );
    expect(saving.isSaving).toBe(true);
    expect(saving.isLoading).toBe(false);

    const failed = reducer(saving, ReceivableActions.receiveFailure({ error: 'receivable.already_received' }));
    expect(failed.isSaving).toBe(false);
    expect(failed.error).toBe('receivable.already_received');
  });
});
