import { FormControl, FormGroup } from '@angular/forms';

/** The consent text in force. Its version goes back with the sign-up. */
export interface LaunchTerms {
  version: number;
  text: string;
}

export interface LaunchSignupRequest {
  storeName: string;
  email: string | null;
  phone: string | null;
  termsVersion: number;
}

export type LaunchSignupForm = FormGroup<{
  storeName: FormControl<string | null>;
  email: FormControl<string | null>;
  phone: FormControl<string | null>;
  consent: FormControl<boolean>;
}>;

/** Key of the message shown on the form. */
export type LaunchSignupError = 'termsChanged' | 'tooMany' | 'invalid' | 'failed';
