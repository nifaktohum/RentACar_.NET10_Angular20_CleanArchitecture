import { InspectionDetail } from "../inspection-form/InspectionDetail";
import { Reservation } from "./reservation.model";

export interface ReservationDetail extends Reservation {
  id: string;                 
  reservationNumber: string;  
  customerId: string;
  customerPhone: string;
  customerEmail: string;
  vehicleId: string;
  vehicleBrand: string;
  vehicleModel: string;
  vehiclePlate: string;
  vehicleImageUrl?: string;
  pickupBranchName: string;
  returnBranchName?: string;
  actualPickupAt?: string;
  actualReturnAt?: string;
  dailyPrice: number;
  billablePrice?: number;
  remainingAmount: number;
  fullPaymentPaid: boolean;
  fullPaymentPaidAt?: string;
  fullPaymentId?: string;
  depositLockDeadline?: string;
  confirmedAt?: string;
  completedAt?: string;
  cancelledAt?: string;
  cancellationReason?: string;
  extras: ReservationExtra[];  
  extrasTotalPrice: number;
  isDepositRefunded?: boolean;
  refundedAmount?: number;
  forfeitedAmount?: number;
  protectionPackageId?: string;
  protectionPackageName?: string;
  protectionDailyPrice?: number;
  protectionDeductibleAmount?: number;
  protectionTotalPrice: number;
  notes?: string;
  adminNotes?: string;
  pickupInspection?: InspectionDetail;
  returnInspection?: InspectionDetail;
  createdAt: string;
}

export interface ReservationExtra {
  extraId: string;
  name: string;
  unitPrice: number;
  quantity: number;
  rentalDayCount: number;
  priceType: string;
  totalPrice: number;
}