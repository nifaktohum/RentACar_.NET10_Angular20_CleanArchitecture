export interface CreateRentalRequest {
  customerId: string;
  vehicleId: string;
  pickupBranchId: string;
  returnBranchId: string | null;
  startDate?: string;
  endDate: string;
  notes: string | null;
  protectionPackageId: string | null; // ✅ YENİ
  extras: CreateRentalExtra[];
  paymentId: string;
}

export interface CreateRentalExtra {
  extraProductId: string;
  quantity: number;
}