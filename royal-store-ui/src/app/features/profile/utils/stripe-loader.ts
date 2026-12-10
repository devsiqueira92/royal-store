import { loadStripe, Stripe } from '@stripe/stripe-js';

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
