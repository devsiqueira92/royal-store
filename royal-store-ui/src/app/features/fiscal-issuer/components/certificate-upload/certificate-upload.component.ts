import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CertificateFile } from '../../interfaces/fiscal-issuer.interface';
import { readFileAsBase64 } from '../../utils/fiscal-issuer.util';

/** Largest .pfx accepted. A real A1 certificate is a few KB. */
const MAX_BYTES = 100 * 1024;

/** Picks the A1 certificate (.pfx/.p12) and hands it over as base64. Never uploads by itself. */
@Component({
  selector: 'app-certificate-upload',
  imports: [ButtonModule, TranslatePipe],
  templateUrl: './certificate-upload.component.html',
  styleUrl: './certificate-upload.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CertificateUploadComponent {
  /** The file picked in this session, if any. */
  readonly file = input<CertificateFile | null>(null);
  /** Whether the provider already holds a certificate: picking a new one replaces it. */
  readonly registered = input(false);
  readonly invalid = input(false);
  readonly disabled = input(false);

  readonly selected = output<CertificateFile>();
  readonly cleared = output<void>();

  protected readonly error = signal<'type' | 'size' | 'read' | null>(null);

  protected async onChange(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const picked = inputEl.files?.[0];
    inputEl.value = '';
    if (!picked) {
      return;
    }
    if (!/\.(pfx|p12)$/i.test(picked.name)) {
      this.error.set('type');
      return;
    }
    if (picked.size > MAX_BYTES) {
      this.error.set('size');
      return;
    }
    try {
      const base64 = await readFileAsBase64(picked);
      this.error.set(null);
      this.selected.emit({ name: picked.name, base64 });
    } catch {
      this.error.set('read');
    }
  }

  protected clear(): void {
    this.error.set(null);
    this.cleared.emit();
  }
}
