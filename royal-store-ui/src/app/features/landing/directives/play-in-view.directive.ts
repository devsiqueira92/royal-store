import { DestroyRef, Directive, ElementRef, afterNextRender, inject, signal } from '@angular/core';

/**
 * Adds `is-playing` while the host is on screen. CSS animations inside the
 * host pause otherwise, so looping illustrations cost nothing off screen.
 */
@Directive({
  selector: '[appPlayInView]',
  host: { '[class.is-playing]': 'playing()' },
})
export class PlayInViewDirective {
  protected readonly playing = signal(false);

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      if (typeof IntersectionObserver === 'undefined') {
        this.playing.set(true);
        return;
      }

      const observer = new IntersectionObserver(
        entries => this.playing.set(entries.some(entry => entry.isIntersecting)),
        { threshold: 0.25 },
      );
      observer.observe(host);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
