import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { FiscalIssuer, SaveFiscalIssuerRequest } from '../interfaces/fiscal-issuer.interface';

@Injectable({ providedIn: 'root' })
export class FiscalIssuerService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/fiscal/issuer`;

  /** Null (204) while the store has not set itself up as issuer. */
  get(): Observable<FiscalIssuer | null> {
    return this.http.get<FiscalIssuer | null>(this.apiUrl).pipe(map(issuer => issuer ?? null));
  }

  save(request: SaveFiscalIssuerRequest): Observable<FiscalIssuer> {
    return this.http.put<FiscalIssuer>(this.apiUrl, request);
  }
}
