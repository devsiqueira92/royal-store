import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '@root/src/environments/environment';
import { StoreSurvey } from '../interfaces/store-survey.interface';

/** `api/account/store-survey`: the store's answers to the onboarding survey (admin only). */
@Injectable({ providedIn: 'root' })
export class StoreSurveyService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/account/store-survey`;

  /** `null` while the store never answered (204). */
  get(): Observable<StoreSurvey | null> {
    return this.http.get<StoreSurvey | null>(this.apiUrl).pipe(map(survey => survey ?? null));
  }

  save(survey: StoreSurvey): Observable<StoreSurvey> {
    return this.http.put<StoreSurvey>(this.apiUrl, survey);
  }
}
