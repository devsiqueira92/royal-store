import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { FiscalCodes } from '../interfaces/fiscal-code.interface';

@Injectable({
  providedIn: 'root',
})
export class FiscalCodeService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/fiscal/codes`;

  get(): Observable<FiscalCodes> {
    return this.http.get<FiscalCodes>(this.apiUrl);
  }
}
