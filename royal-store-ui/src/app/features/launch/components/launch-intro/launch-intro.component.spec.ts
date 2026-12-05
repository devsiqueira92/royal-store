import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { BrandMarkComponent } from '@app/shared/components/brand-mark/brand-mark.component';
import { LaunchIntroComponent } from './launch-intro.component';

describe('LaunchIntroComponent', () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  const render = () => {
    TestBed.configureTestingModule({ providers: [provideZonelessChangeDetection()] });
    const fixture = TestBed.createComponent(LaunchIntroComponent);
    const finished = vi.fn();
    fixture.componentInstance.finished.subscribe(finished);
    fixture.detectChanges();
    const mark = fixture.debugElement.query(By.directive(BrandMarkComponent));
    const state = () => {
      fixture.detectChanges();
      const host: HTMLElement = fixture.nativeElement;
      return [host.dataset['stage'], host.querySelectorAll('.intro__word path').length];
    };
    return { finished, state, markReady: () => mark.componentInstance.finished.emit() };
  };

  it('slides the icon, types the name letter by letter and only then finishes', () => {
    vi.useFakeTimers();
    // Without it the mark has no animation to wait for, and is ready as soon as it is drawn.
    vi.stubGlobal('IntersectionObserver', class { observe() {} disconnect() {} });
    const intro = render();
    expect(intro.state()).toEqual(['mark', 0]);

    intro.markReady();
    vi.advanceTimersByTime(250);
    expect(intro.state()).toEqual(['slide', 0]);
    vi.advanceTimersByTime(650);
    expect(intro.state()).toEqual(['typing', 0]);
    vi.advanceTimersByTime(95 * 3);
    expect(intro.state()).toEqual(['typing', 3]);
    expect(intro.finished).not.toHaveBeenCalled();

    vi.advanceTimersByTime(95 * 7 + 450);
    expect(intro.state()).toEqual(['done', 10]);
    expect(intro.finished).toHaveBeenCalledTimes(1);
  });

  it('finishes at once for who asked for less motion', () => {
    vi.stubGlobal('matchMedia', () => ({ matches: true }));
    const intro = render();
    intro.markReady();
    expect(intro.state()).toEqual(['done', 10]);
    expect(intro.finished).toHaveBeenCalledTimes(1);
  });
});
