import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import {
  AccountDeletionResponse,
  AccountPreferences,
  ActiveSession,
  BillingDetails,
  DeleteAccountRequest,
  Invoice,
  SecurityEvent,
  UpdateProfileRequest,
  UserProfile,
} from '../interfaces/user-account.interface';

/**
 * `api/account/*` (068). GETs that answer 204 ("nothing saved yet") come back as `null`.
 * Billing reads skip the global error toast: they are admin-only, and a manager or seller
 * opening the tab should see an empty state rather than a "Forbidden" toast.
 */
@Injectable({ providedIn: 'root' })
export class AccountService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/account`;
  private readonly quiet = { context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true) };

  /** `GET api/account/data-export` — the user's data as a JSON file (LGPD Art. 18, II and V). */
  exportMyData(): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.apiUrl}/data-export`, { observe: 'response', responseType: 'blob' });
  }

  getProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${this.apiUrl}/profile`);
  }

  updateProfile(request: UpdateProfileRequest): Observable<UserProfile> {
    return this.http.put<UserProfile>(`${this.apiUrl}/profile`, request);
  }

  getSessions(): Observable<ActiveSession[]> {
    return this.http.get<ActiveSession[]>(`${this.apiUrl}/sessions`);
  }

  endOtherSessions(): Observable<ActiveSession[]> {
    return this.http.post<ActiveSession[]>(`${this.apiUrl}/sessions/end-others`, {});
  }

  getActivity(limit = 20): Observable<SecurityEvent[]> {
    return this.http.get<SecurityEvent[]>(`${this.apiUrl}/activity`, { params: { limit } });
  }

  getBillingDetails(): Observable<BillingDetails | null> {
    return this.http.get<BillingDetails | null>(`${this.apiUrl}/billing-profile`, this.quiet);
  }

  saveBillingDetails(details: BillingDetails): Observable<BillingDetails> {
    return this.http.put<BillingDetails>(`${this.apiUrl}/billing-profile`, details);
  }

  getInvoices(limit = 24): Observable<Invoice[]> {
    return this.http.get<Invoice[]>(`${this.apiUrl}/invoices`, { ...this.quiet, params: { limit } });
  }

  /** Quiet: fetched right after sign-in — a failure keeps the device's theme/language, no toast. */
  getPreferences(): Observable<AccountPreferences | null> {
    return this.http.get<AccountPreferences | null>(`${this.apiUrl}/preferences`, this.quiet);
  }

  createPreferences(preferences: AccountPreferences): Observable<AccountPreferences> {
    return this.http.post<AccountPreferences>(`${this.apiUrl}/preferences`, preferences);
  }

  updatePreferences(preferences: AccountPreferences): Observable<AccountPreferences> {
    return this.http.put<AccountPreferences>(`${this.apiUrl}/preferences`, preferences);
  }

  requestDeletion(request: DeleteAccountRequest): Observable<AccountDeletionResponse> {
    return this.http.post<AccountDeletionResponse>(`${this.apiUrl}/deletion`, request);
  }
}
