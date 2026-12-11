

export interface RentalDetail {
  id: string;
  rentalNumber: string;
  customerId: string;
  customerFullName: string;
  customerPhone: string;
  customerEmail: string;
  vehicleId: string;
  vehicleBrand: string;
  vehicleModel: string;
  vehiclePlate: string;
  pickupBranchName: string;
  returnBranchName: string | null;
  startDate: string;
  endDate: string;
  totalDays: number;
  actualPickupAt: string | null;
  actualReturnAt: string | null;
  returnKilometer: number | null;
  dailyPrice: number;
  totalPrice: number;
  billablePrice: number | null;
  fullPaymentPaid: boolean;
  fullPaymentPaidAt: string | null;
  paymentId: string | null;
  status: string;
  cancellationReason: string | null;
  completedAt: string | null;
  cancelledAt: string | null;
  extras: RentalExtra[];
  extrasTotalPrice: number;
  protectionPackageId: string | null;
  protectionPackageName: string | null;
  protectionDailyPrice: number | null;
  protectionDeductibleAmount: number | null;
  protectionTotalPrice: number;
  notes: string | null;
  adminNotes: string | null;
  createdAt: string;
}

export interface RentalExtra {
  id: string;
  rentalId: string;
  extraProductId: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  totalPrice: number;
  priceType: string;
  createdAt: string;
  createdBy: string;
}