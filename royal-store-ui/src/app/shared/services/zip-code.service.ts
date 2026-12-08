import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import {
  catchError,
  debounceTime,
  distinctUntilChanged,
  filter,
  map,
  Observable,
  of,
} from 'rxjs';
import { environment } from '@root/src/environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { ZipCodeAddress } from '../interfaces/zip-code-address.interface';

@Injectable({
  providedIn: 'root',
})
export class ZipCodeService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/zip-codes`;

  /**
   * @param zipCode the 8 digits, no separator
   * @returns null when the zip code is unknown or the lookup can't be reached
   */
  lookup(zipCode: string): Observable<ZipCodeAddress | null> {
    return this.http
      .get<ZipCodeAddress>(`${this.apiUrl}/${zipCode}`, {
        // The caller reports the miss itself; the generic error toast would be noise.
        context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true),
      })
      .pipe(catchError(() => of(null)));
  }

  /**
   * Each complete, well-formed zip code (8 digits) the user settles on in
   * `control`. Only values the user typed count: a pristine control (a record
   * loaded with `reset`) or a disabled one never triggers a request, so
   * opening a saved record doesn't overwrite its address.
   */
  settledZipCodes(control: AbstractControl<string | null>): Observable<string> {
    return control.valueChanges.pipe(
      debounceTime(300),
      filter(() => control.dirty),
      map(value => value?.replace(/\D/g, '') ?? ''),
      distinctUntilChanged(),
      filter(digits => digits.length === 8 && control.enabled && control.valid),
    );
  }
}
