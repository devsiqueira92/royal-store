import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

/** Wire shape of `GET api/dashboard/sales` (069). Months are `yyyy-MM`. */
export interface SalesDashboard {
  month: string;
  compareMonth: string;
  timeZone: string;
  /** The month shown is still running: KPIs of both months stop at `cutOffDay`. */
  isMonthInProgress: boolean;
  cutOffDay: number;
  current: DashboardKpis;
  previous: DashboardKpis;
  daily: DailyRevenuePoint[];
  byHour: HourlySalesPoint[];
  byPaymentMethod: PaymentMethodBreakdown[];
  byCategory: CategoryBreakdown[];
  topProducts: TopProduct[];
  stockAlerts: StockAlert[];
}

export interface DashboardKpis {
  revenue: number;
  salesCount: number;
  averageTicket: number;
  itemsSold: number;
  /** Everything withheld from the sales by payment fees. */
  paymentFees: number;
  /** What customers paid on top to cover those fees. */
  paymentFeesPassedOn: number;
  /** After payment fees. */
  grossProfit: number;
  marginPercentage: number;
  discounts: number;
  identifiedCustomers: number;
}

/** Null where the day does not exist in that month or has not happened yet. */
export interface DailyRevenuePoint {
  day: number;
  revenue: number | null;
  compareRevenue: number | null;
}

export interface HourlySalesPoint {
  hour: number;
  salesCount: number;
  revenue: number;
}

export type FiscalPaymentType =
  | 'cash'
  | 'creditCard'
  | 'debitCard'
  | 'storeCard'
  | 'giftCard'
  | 'bankSlip'
  | 'pixDynamic'
  | 'cashbackOrLoyalty'
  | 'pixStatic'
  | 'storeCredit'
  | 'other';

export interface PaymentMethodBreakdown {
  paymentId: string;
  /** Translate with the `paymentMethodType` pipe / `paymentMethodTypeKey`. */
  paymentMethod: PaymentMethodType;
  fiscalType: FiscalPaymentType;
  amount: number;
  compareAmount: number;
  /** Sales that used this method (a split payment counts once per method). */
  count: number;
  sharePercentage: number;
}

export interface CategoryBreakdown {
  /** Null for products whose category no longer resolves. */
  categoryId: string | null;
  name: string;
  color: string | null;
  revenue: number;
  compareRevenue: number;
  itemsSold: number;
  compareItemsSold: number;
  sharePercentage: number;
}

export interface TopProduct {
  productId: string;
  name: string;
  quantity: number;
  revenue: number;
}

export interface StockAlert {
  variantId: string;
  productId: string;
  productName: string;
  variantLabel: string | null;
  quantity: number;
  minQuantity: number;
  status: 'outOfStock' | 'lowStock';
}

export interface SalesDashboardRequest {
  /** `yyyy-MM`; omitted → current month. */
  month?: string | null;
  /** `yyyy-MM`; omitted → month before `month`. */
  compareMonth?: string | null;
  /** IANA id; omitted → America/Sao_Paulo. */
  timeZone?: string | null;
}
