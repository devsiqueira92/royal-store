import { Injectable, signal } from '@angular/core';

/**
 * Lets a form ask its collapsible sections (FormLayoutComponent) to open the ones
 * holding invalid fields, so a failed submit never hides the errors inside a
 * collapsed panel. Provide it on the form component; sections inject it optionally.
 */
@Injectable()
export class FormRevealService {
  private readonly requestCount = signal(0);
  readonly requests = this.requestCount.asReadonly();

  reveal(): void {
    this.requestCount.update(count => count + 1);
  }
}

/** Invalid controls without invalid descendants: the actual fields, not their wrappers. */
export function invalidFields(root: Element): HTMLElement[] {
  return Array.from(root.querySelectorAll<HTMLElement>('.ng-invalid')).filter(
    element => !element.querySelector('.ng-invalid'),
  );
}

const FOCUSABLE = 'input:not([type="hidden"]), textarea, select, button, [tabindex]:not([tabindex="-1"])';

/** Focuses (and scrolls to) the first invalid field under `root`. */
export function focusFirstInvalid(root: Element): boolean {
  const field = invalidFields(root)[0];
  if (!field) return false;

  const target = field.matches(FOCUSABLE) ? field : field.querySelector<HTMLElement>(FOCUSABLE);
  (target ?? field).scrollIntoView({ block: 'center' });
  target?.focus({ preventScroll: true });
  return true;
}
