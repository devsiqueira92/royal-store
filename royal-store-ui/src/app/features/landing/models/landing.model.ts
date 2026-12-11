/**
 * Presentation models for the public landing page.
 *
 * Every user-facing string lives in `assets/i18n/*.json`; the models below carry
 * only translation KEYS plus structural/visual metadata.
 */

/** Smooth-scroll anchor in the fixed navbar. `id` doubles as the section's DOM id. */
export interface LandingNavLink {
  readonly id: string;
  readonly labelKey: string;
}

export interface LandingFeature {
  readonly id: string;
  readonly icon: string;
  readonly titleKey: string;
  readonly descriptionKey: string;
  /** Sold separately from the base subscription. */
  readonly addon: boolean;
}

/** One animated walkthrough in the "how it works" section. */
export type LandingUsageVariant = 'pos' | 'dashboard';

export interface LandingUsage {
  readonly id: string;
  readonly variant: LandingUsageVariant;
  readonly titleKey: string;
  readonly altKey: string;
  readonly stepKeys: readonly string[];
}

export type BillingCycle = 'monthly' | 'annual';

/** Modular pricing: one base subscription plus optional add-ons. */
export interface LandingPricing {
  /** Base subscription, per month, on the monthly cycle. */
  readonly monthlyPrice: number;
  /** Months charged for a 12-month annual subscription. */
  readonly annualMonthsCharged: number;
  readonly includedKeys: readonly string[];
  readonly addons: readonly LandingAddon[];
}

export interface LandingAddon {
  readonly id: string;
  readonly icon: string;
  readonly nameKey: string;
  readonly descriptionKey: string;
  /** Monthly price; `null` while it is not announced yet. */
  readonly monthlyPrice: number | null;
}

/** Prices already formatted for the active language. */
export interface LandingPriceView {
  readonly amount: string;
  readonly periodKey: string;
  /** Per-month equivalent, only on the annual cycle. */
  readonly monthlyEquivalent: string | null;
}

export interface LandingFaq {
  readonly id: string;
  readonly questionKey: string;
  readonly answerKey: string;
  /** Bullet list shown after the answer. */
  readonly itemKeys?: readonly string[];
  /** Small print shown after the list. */
  readonly noteKey?: string;
}

/** One benefit of the founder program (beta). */
export interface LandingFounderBenefit {
  readonly id: string;
  readonly icon: string;
  readonly labelKey: string;
}

export interface LandingFooterLink {
  readonly id: string;
  readonly labelKey: string;
  /** In-app route; in-page links use `anchor` instead. */
  readonly route?: readonly string[];
  readonly anchor?: string;
}

export interface LandingFooterColumn {
  readonly id: string;
  readonly titleKey: string;
  readonly links: readonly LandingFooterLink[];
}
