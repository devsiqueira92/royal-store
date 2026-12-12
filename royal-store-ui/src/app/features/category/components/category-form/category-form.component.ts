import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { startWith, switchMap } from 'rxjs';
import {
  CATEGORY_COLOR_NAMES,
  CATEGORY_COLOR_PALETTE,
} from '../../constants/category-colors.constant';
import {
  Category,
  CategoryFormControls,
} from '../../interfaces/category.interface';
import { CategoryRequest } from '../../interfaces/category-request.interface';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { TextareaFieldComponent } from '@app/shared/components/form-fields/textarea-field/textarea-field.component';
import { ButtonComponent } from '@app/shared/components/button/button.component';

const ARROW_STEP: Readonly<Record<string, number>> = {
  ArrowRight: 1,
  ArrowDown: 1,
  ArrowLeft: -1,
  ArrowUp: -1,
};

@Component({
  selector: 'app-category-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    InputFieldComponent,
    TextareaFieldComponent,
    ButtonComponent,
  ],
  templateUrl: './category-form.component.html',
  styleUrl: './category-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoryFormComponent {
  category = input<Category>();
  mode = input.required<string>();
  parentForm = input.required<FormGroup<CategoryFormControls>>();

  /** Not `submit`: the native submit event bubbles to the host and would fire it too. */
  saved = output<CategoryRequest>();

  protected readonly colorPalette = CATEGORY_COLOR_PALETTE;
  protected readonly colorNames = CATEGORY_COLOR_NAMES;

  /** The color lives in the form, so editing starts from the category's own color. */
  private readonly colorValue = toSignal(
    toObservable(this.parentForm).pipe(
      switchMap(form =>
        form.controls.color.valueChanges.pipe(startWith(form.controls.color.value)),
      ),
    ),
  );

  protected readonly selectedColor = computed(
    () => this.colorValue() ?? CATEGORY_COLOR_PALETTE[0],
  );

  protected selectColor(color: string): void {
    const control = this.parentForm().controls.color;
    control.setValue(color);
    control.markAsDirty();
  }

  /** Radio-group keys: arrows move the choice and the focus along the palette. */
  protected onColorKeydown(event: KeyboardEvent): void {
    const step = ARROW_STEP[event.key];
    if (!step) {
      return;
    }
    event.preventDefault();

    const palette = this.colorPalette;
    const current = Math.max(palette.indexOf(this.selectedColor()), 0);
    const next = (current + step + palette.length) % palette.length;
    this.selectColor(palette[next]);

    const group = event.currentTarget as HTMLElement;
    group.querySelectorAll<HTMLButtonElement>('[role="radio"]')[next]?.focus();
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();

    if (this.parentForm().invalid) {
      this.parentForm().markAllAsTouched();
      return;
    }

    const { id, name, description } = this.parentForm().getRawValue();
    const trimmedDescription = description?.trim();

    this.saved.emit({
      id,
      name: (name ?? '').trim(),
      description: trimmedDescription ? trimmedDescription : undefined,
      color: this.selectedColor(),
    });
  }
}
