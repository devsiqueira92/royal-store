import {
  LandingFaq,
  LandingFeature,
  LandingFounderBenefit,
  LandingFooterColumn,
  LandingNavLink,
  LandingPricing,
  LandingUsage,
} from '../models/landing.model';

/** Section ids used for both the DOM anchors and the navbar links. */
export const LANDING_SECTION_IDS = {
  features: 'funcionalidades',
  usage: 'como-funciona',
  founders: 'fundadores',
  pricing: 'preco',
  faq: 'duvidas',
} as const;

/**
 * Beta: prices are not public yet. The pricing section, its nav and footer links stay hidden
 * until this is `true` again.
 */
export const LANDING_PRICING_VISIBLE = false;

export const LANDING_NAV_LINKS: readonly LandingNavLink[] = [
  { id: LANDING_SECTION_IDS.features, labelKey: 'landing.nav.features' },
  { id: LANDING_SECTION_IDS.usage, labelKey: 'landing.nav.howItWorks' },
  { id: LANDING_SECTION_IDS.founders, labelKey: 'landing.nav.founders' },
  ...(LANDING_PRICING_VISIBLE
    ? [{ id: LANDING_SECTION_IDS.pricing, labelKey: 'landing.nav.pricing' }]
    : []),
  { id: LANDING_SECTION_IDS.faq, labelKey: 'landing.nav.faq' },
];

const founderBenefit = (id: string, icon: string): LandingFounderBenefit => ({
  id,
  icon,
  labelKey: `landing.founders.benefits.${id}`,
});

/** Founder program: limited to the first 20 stores of the beta. */
export const LANDING_FOUNDER_BENEFITS: readonly LandingFounderBenefit[] = [
  founderBenefit('discount', 'pi pi-percentage'),
  founderBenefit('earlyAccess', 'pi pi-bolt'),
  founderBenefit('priorityChannel', 'pi pi-comments'),
  founderBenefit('roadmap', 'pi pi-compass'),
  founderBenefit('exclusive', 'pi pi-star'),
];

const feature = (id: string, icon: string, addon = false): LandingFeature => ({
  id,
  icon,
  addon,
  titleKey: `landing.features.${id}.title`,
  descriptionKey: `landing.features.${id}.description`,
});

export const LANDING_FEATURES: readonly LandingFeature[] = [
  feature('pos', 'pi pi-shopping-cart'),
  feature('cashShift', 'pi pi-wallet'),
  feature('inventory', 'pi pi-box'),
  feature('dashboard', 'pi pi-chart-bar'),
  feature('customers', 'pi pi-users'),
  feature('team', 'pi pi-shield'),
  feature('loyalty', 'pi pi-star', true),
  feature('pricingTools', 'pi pi-calculator', true),
  feature('labels', 'pi pi-tags', true),
];

export const LANDING_USAGES: readonly LandingUsage[] = [
  {
    id: 'pos',
    variant: 'pos',
    titleKey: 'landing.usage.pos.title',
    altKey: 'landing.usage.pos.alt',
    stepKeys: ['landing.usage.pos.s1', 'landing.usage.pos.s2', 'landing.usage.pos.s3'],
  },
  {
    id: 'dashboard',
    variant: 'dashboard',
    titleKey: 'landing.usage.dashboard.title',
    altKey: 'landing.usage.dashboard.alt',
    stepKeys: [
      'landing.usage.dashboard.s1',
      'landing.usage.dashboard.s2',
      'landing.usage.dashboard.s3',
    ],
  },
];

/**
 * Modular pricing. Base price is fixed for now; add-on prices are announced at
 * launch (`null` renders "price at launch").
 */
export const LANDING_PRICING: LandingPricing = {
  monthlyPrice: 119,
  annualMonthsCharged: 10,
  includedKeys: [
    'landing.pricing.included.pos',
    'landing.pricing.included.cashShift',
    'landing.pricing.included.inventory',
    'landing.pricing.included.dashboard',
    'landing.pricing.included.customers',
    'landing.pricing.included.team',
  ],
  addons: [
    {
      id: 'loyalty',
      icon: 'pi pi-star',
      nameKey: 'landing.features.loyalty.title',
      descriptionKey: 'landing.pricing.addons.loyalty',
      monthlyPrice: null,
    },
    {
      id: 'pricingTools',
      icon: 'pi pi-calculator',
      nameKey: 'landing.features.pricingTools.title',
      descriptionKey: 'landing.pricing.addons.pricingTools',
      monthlyPrice: null,
    },
    {
      id: 'labels',
      icon: 'pi pi-tags',
      nameKey: 'landing.features.labels.title',
      descriptionKey: 'landing.pricing.addons.labels',
      monthlyPrice: null,
    },
  ],
};

const faq = (id: string, extra: Pick<LandingFaq, 'itemKeys' | 'noteKey'> = {}): LandingFaq => ({
  id,
  questionKey: `landing.faq.${id}.question`,
  answerKey: `landing.faq.${id}.answer`,
  ...extra,
});

/** No prices while `LANDING_PRICING_VISIBLE` is off. */
export const LANDING_FAQS: readonly LandingFaq[] = [
  faq('beta'),
  faq('founders', {
    itemKeys: LANDING_FOUNDER_BENEFITS.map(benefit => benefit.labelKey),
    noteKey: 'landing.faq.founders.note',
  }),
  faq('modular'),
  faq('install'),
  faq('data'),
];

export const LANDING_FOOTER_COLUMNS: readonly LandingFooterColumn[] = [
  {
    id: 'product',
    titleKey: 'landing.footer.product.title',
    links: [
      {
        id: 'features',
        labelKey: 'landing.nav.features',
        anchor: LANDING_SECTION_IDS.features,
      },
      { id: 'usage', labelKey: 'landing.nav.howItWorks', anchor: LANDING_SECTION_IDS.usage },
      { id: 'founders', labelKey: 'landing.nav.founders', anchor: LANDING_SECTION_IDS.founders },
      ...(LANDING_PRICING_VISIBLE
        ? [{ id: 'pricing', labelKey: 'landing.nav.pricing', anchor: LANDING_SECTION_IDS.pricing }]
        : []),
    ],
  },
  {
    id: 'account',
    titleKey: 'landing.footer.account.title',
    links: [
      { id: 'register', labelKey: 'landing.nav.cta', route: ['/auth/register'] },
      { id: 'login', labelKey: 'landing.nav.login', route: ['/auth/login'] },
      { id: 'faq', labelKey: 'landing.nav.faq', anchor: LANDING_SECTION_IDS.faq },
    ],
  },
];
