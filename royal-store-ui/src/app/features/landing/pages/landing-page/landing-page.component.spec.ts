import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { provideHttpClient } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { LandingPageComponent } from './landing-page.component';
import {
  LANDING_FAQS,
  LANDING_FEATURES,
  LANDING_FOUNDER_BENEFITS,
} from '../../data/landing.content';

describe('LandingPageComponent', () => {
  it('renders every landing section without template errors', async () => {
    await TestBed.configureTestingModule({
      imports: [LandingPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideTranslateService({})],
    }).compileComponents();

    const fixture = TestBed.createComponent(LandingPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const host = fixture.nativeElement as HTMLElement;

    expect(host.querySelector('h1')).toBeTruthy();
    expect(host.querySelector('app-landing-hero-visual')).toBeTruthy();
    expect(host.querySelectorAll('.card').length).toBe(LANDING_FEATURES.length);
    expect(host.querySelectorAll('.benefit').length).toBe(LANDING_FOUNDER_BENEFITS.length);
    // Beta: no prices on the page.
    expect(host.querySelector('.plan')).toBeNull();
    expect(host.querySelector('.addon')).toBeNull();
    expect(host.querySelectorAll('p-accordion-panel').length).toBe(LANDING_FAQS.length);
    expect(host.querySelector('img[src$="horizontal-color.svg"]')).toBeTruthy();
    expect(host.querySelector('.landing__skip')).toBeTruthy();
  });
});
