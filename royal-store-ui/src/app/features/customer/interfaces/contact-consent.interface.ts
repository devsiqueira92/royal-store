/** Since when a customer accepts to be phoned with offers and gifts, and which text they accepted. */
export interface ContactConsent {
  acceptedAt: string;
  termsVersion: number;
}

/** A published text. Only the last one can be accepted. */
export interface ContactTerms {
  version: number;
  /** In Portuguese whatever the language of the app, because it is read to the customer. */
  text: string;
}

/** What the customer said. Sent only when it changes: without it the API leaves them as they are. */
export type ContactConsentRequest =
  // The version that was on the screen, which is what the customer was told.
  | { accepted: true; termsVersion: number }
  | { accepted: false };
