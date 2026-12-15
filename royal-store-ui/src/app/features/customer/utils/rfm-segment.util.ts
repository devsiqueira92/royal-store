import { RfmSegment } from '../interfaces/customer-purchase.interface';

/** PrimeIcons class of each RFM segment (customer details and checkout picker). */
export const RFM_SEGMENT_ICONS: Readonly<Record<RfmSegment, string>> = {
  noPurchases: 'pi-shopping-cart',
  champion: 'pi-trophy',
  loyal: 'pi-heart',
  new: 'pi-star',
  atRisk: 'pi-exclamation-triangle',
  lost: 'pi-user-minus',
  regular: 'pi-user',
};
