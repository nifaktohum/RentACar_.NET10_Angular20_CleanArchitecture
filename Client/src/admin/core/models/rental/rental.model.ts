export interface Rental {
  id: string;
  rentalNumber: string;
  customerFullName: string;
  vehicleInfo: string;
  startDate: string;
  endDate: string;
  totalDays: number;
  status: 'Pending' | 'Active' | 'Completed' | 'Cancelled' | string;
  totalPrice: number;
  fullPaymentPaid: boolean;
  createdAt: string;
  hasPickupInspection?: boolean;
  hasReturnInspection?: boolean;
  pickupInspection?: unknown | null;
  actualPickupAt?: string | null;
}