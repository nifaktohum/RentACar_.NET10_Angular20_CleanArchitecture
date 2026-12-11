export interface CreateReservationExtra {
  extraProductId: string;
  quantity: number;
}

export interface CreateReservationRequest {
  customerId: string;
  vehicleId: string;
  pickupBranchId: string;
  returnBranchId: string | null;
  plannedStartDate: string;
  plannedEndDate: string;
  notes: string | null;
  protectionPackageId: string | null;   // ✅ YENİ
  extras: CreateReservationExtra[];
}