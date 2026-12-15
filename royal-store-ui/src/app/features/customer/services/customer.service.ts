import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Customer } from '../interfaces/customer.interface';
import { CreateCustomerRequest } from '../interfaces/create-customer-request.interface';
import { UpdateCustomerRequest } from '../interfaces/update-customer-request.interface';
import { CashbackEntry } from '../interfaces/cashback-entry.interface';
import { ContactTerms } from '../interfaces/contact-consent.interface';
import { CustomerSearchItem } from '../interfaces/customer-search-item.interface';
import { CustomerPurchaseHistory } from '../interfaces/customer-purchase.interface';

@Injectable({
  providedIn: 'root',
})
export class CustomerService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/customers`;

  create(request: CreateCustomerRequest): Observable<Customer> {
    return this.http.post<Customer>(this.apiUrl, request);
  }

  update(id: string, request: UpdateCustomerRequest): Observable<Customer> {
    return this.http.put<Customer>(`${this.apiUrl}/${id}`, request);
  }

  deactivate(id: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/deactivate`, {});
  }

  reactivate(id: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/reactivate`, {});
  }

  getAll(): Observable<Customer[]> {
    return this.http.get<Customer[]>(this.apiUrl);
  }

  /** Up to 5 active customers matching the term on name, document or phone. */
  search(search: string): Observable<CustomerSearchItem[]> {
    const params = search ? new HttpParams().set('search', search) : undefined;
    return this.http.get<CustomerSearchItem[]>(`${this.apiUrl}/search`, { params });
  }

  getById(id: string): Observable<Customer> {
    return this.http.get<Customer>(`${this.apiUrl}/${id}`);
  }

  /** Every published text a customer accepts to be phoned, the current one last. */
  getContactTerms(): Observable<ContactTerms[]> {
    return this.http.get<ContactTerms[]>(`${this.apiUrl}/contact-terms`);
  }

  getCashbackHistory(id: string): Observable<CashbackEntry[]> {
    return this.http.get<CashbackEntry[]>(
      `${this.apiUrl}/${id}/cashback-history`,
    );
  }

  /** RFM summary of every sale of the customer plus the latest `take` sales (API default 10, at most 50; 0 = RFM only). */
  getPurchaseHistory(
    id: string,
    take?: number,
  ): Observable<CustomerPurchaseHistory> {
    const params =
      take !== undefined ? new HttpParams().set('take', take) : undefined;
    return this.http.get<CustomerPurchaseHistory>(
      `${this.apiUrl}/${id}/purchases`,
      { params },
    );
  }

  // Usable balance: what the customer can actually spend right now (never negative).
  getCashbackBalance(id: string): Observable<number> {
    return this.http.get<number>(`${this.apiUrl}/${id}/cashback-balance`);
  }
}
