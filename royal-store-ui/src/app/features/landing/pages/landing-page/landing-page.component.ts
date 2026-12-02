import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  DOCUMENT,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map, startWith } from 'rxjs';
import { BillingCycle, LandingPriceView } from '../../models/landing.model';
import {
  LANDING_FAQS,
  LANDING_FEATURES,
  LANDING_FOOTER_COLUMNS,
  LANDING_NAV_LINKS,
  LANDING_PRICING,
  LANDING_SECTION_IDS,
  LANDING_USAGES,
} from '../../data/landing.content';
import { formatBrl } from '../../utils/landing-price.util';
import { LandingNavbarComponent } from '../../components/landing-navbar/landing-navbar.component';
import { LandingHeroComponent } from '../../components/landing-hero/landing-hero.component';
import { LandingFeaturesComponent } from '../../components/landing-features/landing-features.component';
import { LandingUsageComponent } from '../../components/landing-usage/landing-usage.component';
import { LandingPricingComponent } from '../../components/landing-pricing/landing-pricing.component';
import { LandingFaqComponent } from '../../components/landing-faq/landing-faq.component';
import { LandingFinalCtaComponent } from '../../components/landing-final-cta/landing-final-cta.component';
import { LandingFooterComponent } from '../../components/landing-footer/landing-footer.component';

/**
 * Public marketing page.
 *
 * Smart component: owns the billing cycle, the active section, price formatting
 * for the active language, the smooth-scroll navigation and the document title.
 * Every section below is presentational.
 */
@Component({
  selector: 'app-landing-page',
  imports: [
    TranslatePipe,
    LandingNavbarComponent,
    LandingHeroComponent,
    LandingFeaturesComponent,
    LandingUsageComponent,
    LandingPricingComponent,
    LandingFaqComponent,
    LandingFinalCtaComponent,
    LandingFooterComponent,
  ],
  templateUrl: './landing-page.component.html',
  styleUrl: './landing-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingPageComponent {
  protected readonly sectionIds = LANDING_SECTION_IDS;
  protected readonly navLinks = LANDING_NAV_LINKS;
  protected readonly features = LANDING_FEATURES;
  protected readonly usages = LANDING_USAGES;
  protected readonly pricing = LANDING_PRICING;
  protected readonly faqs = LANDING_FAQS;
  protected readonly footerColumns = LANDING_FOOTER_COLUMNS;
  protected readonly currentYear = new Date().getFullYear();

  /** Annual is pre-selected: it is the cheaper option. */
  protected readonly billingCycle = signal<BillingCycle>('annual');
  protected readonly activeSection = signal<string | null>(null);

  private readonly document = inject(DOCUMENT);
  private readonly title = inject(Title);
  private readonly translate = inject(TranslateService);

  private readonly pageTitle = toSignal(this.translate.stream('landing.meta.title'));
  protected readonly lang = toSignal(
    this.translate.onLangChange.pipe(
      map(event => event.lang),
      startWith(this.translate.getCurrentLang() ?? 'pt'),
    ),
    { initialValue: 'pt' },
  );

  /** Base subscription per month, formatted for the active language. */
  protected readonly basePrice = computed(() =>
    formatBrl(this.pricing.monthlyPrice, this.lang()),
  );

  protected readonly priceView = computed<LandingPriceView>(() => {
    const { monthlyPrice, annualMonthsCharged } = this.pricing;
    const lang = this.lang();

    if (this.billingCycle() === 'monthly') {
      return {
        amount: formatBrl(monthlyPrice, lang),
        periodKey: 'landing.pricing.perMonth',
        monthlyEquivalent: null,
      };
    }

    const annual = monthlyPrice * annualMonthsCharged;
    return {
      amount: formatBrl(annual, lang),
      periodKey: 'landing.pricing.perYear',
      monthlyEquivalent: formatBrl(annual / 12, lang),
    };
  });

  constructor() {
    const destroyRef = inject(DestroyRef);

    effect(() => {
      const pageTitle = this.pageTitle();
      if (typeof pageTitle === 'string' && pageTitle.length > 0) {
        this.title.setTitle(pageTitle);
      }
    });

    afterNextRender(() => {
      const observer = this.observeSections();
      destroyRef.onDestroy(() => observer?.disconnect());
    });
  }

  /**
   * Scrolls to a section and moves focus there, so keyboard and screen-reader
   * users land where sighted users do. Jumps under `prefers-reduced-motion`.
   */
  protected scrollToSection(sectionId: string): void {
    const target = this.document.getElementById(sectionId);
    if (!target) {
      return;
    }

    const reduce = this.document.defaultView?.matchMedia?.(
      '(prefers-reduced-motion: reduce)',
    ).matches;

    target.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'start' });
    target.focus({ preventScroll: true });
  }

  /** Tracks the section in view to keep the navbar's active link in sync. */
  private observeSections(): IntersectionObserver | null {
    if (typeof IntersectionObserver === 'undefined') {
      return null;
    }

    const observer = new IntersectionObserver(
      entries => {
        const visible = entries
          .filter(entry => entry.isIntersecting)
          .sort((a, b) => b.intersectionRatio - a.intersectionRatio)[0];

        if (visible) {
          this.activeSection.set(visible.target.id);
        }
      },
      { rootMargin: '-20% 0px -60% 0px', threshold: [0.1, 0.35] },
    );

    for (const id of Object.values(LANDING_SECTION_IDS)) {
      const element = this.document.getElementById(id);
      if (element) {
        observer.observe(element);
      }
    }

    return observer;
  }
}
