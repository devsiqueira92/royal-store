import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CashShift } from '../interfaces/cash-shift.interface';
import { OpenCashShiftRequest } from '../interfaces/open-cash-shift-request.interface';
import { CloseCashShiftRequest } from '../interfaces/close-cash-shift-request.interface';
import { CloseCashShiftResponse } from '../interfaces/close-cash-shift-response.interface';
import { PendingValidationShift } from '../interfaces/pending-validation-shift.interface';
import { RecordCashMovementRequest } from '../interfaces/record-cash-movement-request.interface';
import { CashMovementResponse } from '../interfaces/cash-movement-response.interface';
import { CashShiftListItem } from '../interfaces/cash-shift-list-item.interface';
import { CashShiftDetails } from '../interfaces/cash-shift-details.interface';
import { CursorPage, CursorPageParams } from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';

@Injectable({
  providedIn: 'root',
})
export class CashShiftService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/cash-shifts`;

  getAll(): Observable<CashShiftListItem[]> {
    return this.http.get<CashShiftListItem[]>(this.apiUrl);
  }

  getById(shiftId: string): Observable<CashShiftDetails> {
    return this.http.get<CashShiftDetails>(`${this.apiUrl}/${shiftId}`);
  }

  getCurrent(): Observable<CashShift | null> {
    return this.http.get<CashShift | null>(`${this.apiUrl}/current`);
  }

  open(request: OpenCashShiftRequest): Observable<CashShift> {
    return this.http.post<CashShift>(this.apiUrl, request);
  }

  /** Closes the caller's own open shift, or the shift `shiftId` when given. */
  close(
    request: CloseCashShiftRequest,
    shiftId?: string,
  ): Observable<CloseCashShiftResponse> {
    const url = shiftId
      ? `${this.apiUrl}/${shiftId}/close`
      : `${this.apiUrl}/close`;
    return this.http.patch<CloseCashShiftResponse>(url, request);
  }
  getPendingValidation(): Observable<PendingValidationShift[]> {
    return this.http.get<PendingValidationShift[]>(`${this.apiUrl}/pending-validation`);
  }

  /** A shift the system closed at the end of its day: counted and confirmed. */
  confirm(request: CloseCashShiftRequest, shiftId: string): Observable<CloseCashShiftResponse> {
    return this.http.patch<CloseCashShiftResponse>(`${this.apiUrl}/${shiftId}/confirm`, request);
  }


  getMovements(
    shiftId: string,
    page?: CursorPageParams,
  ): Observable<CursorPage<CashMovementResponse>> {
    return this.http.get<CursorPage<CashMovementResponse>>(
      `${this.apiUrl}/${shiftId}/movements`,
      { params: withCursorPageParams(new HttpParams(), page) },
    );
  }

  recordSupplement(
    request: RecordCashMovementRequest,
  ): Observable<CashMovementResponse> {
    return this.http.post<CashMovementResponse>(
      `${this.apiUrl}/current/supplements`,
      request,
    );
  }

  recordWithdrawal(
    request: RecordCashMovementRequest,
  ): Observable<CashMovementResponse> {
    return this.http.post<CashMovementResponse>(
      `${this.apiUrl}/current/withdrawals`,
      request,
    );
  }
}
