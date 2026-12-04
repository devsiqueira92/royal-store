import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  IbsCbsClassification,
  IbsCbsCst,
  IbsCbsRule,
  IbsCbsRuleRequest,
} from '../interfaces/ibs-cbs.interface';

@Injectable({ providedIn: 'root' })
export class IbsCbsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/ibs-cbs`;

  getCsts(): Observable<IbsCbsCst[]> {
    return this.http.get<IbsCbsCst[]>(`${this.apiUrl}/csts`);
  }

  getClassifications(): Observable<IbsCbsClassification[]> {
    return this.http.get<IbsCbsClassification[]>(`${this.apiUrl}/classifications`);
  }

  getRules(): Observable<IbsCbsRule[]> {
    return this.http.get<IbsCbsRule[]>(`${this.apiUrl}/rules`);
  }

  createRule(request: IbsCbsRuleRequest): Observable<IbsCbsRule> {
    return this.http.post<IbsCbsRule>(`${this.apiUrl}/rules`, request);
  }

  updateRule(id: string, request: IbsCbsRuleRequest): Observable<IbsCbsRule> {
    return this.http.put<IbsCbsRule>(`${this.apiUrl}/rules/${id}`, request);
  }

  deleteRule(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/rules/${id}`);
  }
}
