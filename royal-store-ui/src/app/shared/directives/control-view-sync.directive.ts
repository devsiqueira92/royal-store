import {
  ChangeDetectorRef,
  DestroyRef,
  Directive,
  DoCheck,
  inject,
} from '@angular/core';
import { AbstractControl, NgControl } from '@angular/forms';
import { Subscription } from 'rxjs';

/**
 * Keeps OnPush form-field components in step with their control when it is
 * changed from code (`setValue`, `patchValue`, `disable`, `reset`, …).
 *
 * PrimeNG reads the control's value in `ngDoCheck` (pInputText) or in host
 * bindings (p-select, …) to set the `p-filled` state the float label relies
 * on. Both only run when the field component's view is checked. A status
 * change (`disable()`, …) refreshes the view through the forms' status
 * signals, but a plain value change from code doesn't — so a value written
 * into an already disabled field (the address fields filled by ViaCEP) left
 * the label sitting over the text. Every control event now marks the view
 * for check.
 *
 * The selector matches `formControlName`/`formControl` on its own: importing
 * the directive in a component is enough, no template change needed.
 */
@Directive({
  selector: '[formControlName], [formControl]',
})
export class ControlViewSyncDirective implements DoCheck {
  private readonly ngControl = inject(NgControl, { self: true });
  private readonly changeDetector = inject(ChangeDetectorRef);

  private control: AbstractControl | null = null;
  private subscription?: Subscription;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.subscription?.unsubscribe());
  }

  // `formControlName` only resolves its control once the directives on the
  // element ran `ngOnChanges`, and the parent may swap the form or name later:
  // re-subscribe whenever the bound control is a different instance.
  ngDoCheck(): void {
    const control = this.ngControl.control;
    if (control === this.control) {
      return;
    }

    this.subscription?.unsubscribe();
    this.control = control;
    this.subscription = control?.events.subscribe(() =>
      this.changeDetector.markForCheck(),
    );
  }
}
