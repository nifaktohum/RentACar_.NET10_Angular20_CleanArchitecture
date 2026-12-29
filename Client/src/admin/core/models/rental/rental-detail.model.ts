import { RentalExtra } from "../rental-extra/rental-extra.model";

export interface RentalDetailModel {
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
  status: 'Pending' | 'Active' | 'Overdue' | 'Completed' | 'Cancelled';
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
  pickupInspection: InspectionDetail | null;  
  returnInspection: InspectionDetail | null;  
  notes: string | null;
  adminNotes: string | null;
  createdAt: string;
}

export interface InspectionDetail {
  id: string;
  type: 'Pickup' | 'Return';
  kilometer: number;
  fuelLevel: number;
  notes: string | null;
  customerSignatureBase64: string | null;
  videoUrl: string | null;
  damages: any[];
  photos: any[];
}