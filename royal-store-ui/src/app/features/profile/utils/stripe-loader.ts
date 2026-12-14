// `pure`: the default entry injects Stripe.js (and its fraud telemetry to m.stripe.com) as soon as
// the module is imported, i.e. on opening the profile. This one waits for the first loadStripe call.
import { loadStripe } from '@stripe/stripe-js/pure';
import type { Stripe } from '@stripe/stripe-js';

/** One Stripe.js per publishable key for the app's lifetime (Stripe.js must not be loaded twice). */
const stripeByKey = new Map<string, Promise<Stripe | null>>();

export const stripeFor = (key: string): Promise<Stripe | null> => {
  let stripe = stripeByKey.get(key);
  if (!stripe) {
    stripe = loadStripe(key);
    stripeByKey.set(key, stripe);
  }
  return stripe;
};
