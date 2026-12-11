export interface CloseCashShiftResponse {
  id: string;
  closedAt: string;
  expectedEndingCash: number;
  actualEndingCash: number;
  closingNote: string | null;
}
