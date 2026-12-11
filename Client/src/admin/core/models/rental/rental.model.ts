export interface Rental {
  id: string;
  rentalNumber: string;
  customerFullName: string;
  vehicleInfo: string;
  startDate: string;
  endDate: string;
  totalDays: number;
  status: string; // 'Active' | 'Completed' | 'Cancelled'
  totalPrice: number;
  fullPaymentPaid: boolean;
  createdAt: string;
}