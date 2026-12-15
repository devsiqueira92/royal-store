/** `GET api/cash-shifts/pending-validation`: one of the caller's shifts closed by the system, waiting for validation.
 * While there is one, the caller cannot open another. */
export interface PendingValidationShift {
  id: string;
  openedAt: string;
}

/** The API's refusal to open a shift while one waits for validation. */
export const PENDING_VALIDATION_ERROR_CODE = 'cashshift.pending_validation';
