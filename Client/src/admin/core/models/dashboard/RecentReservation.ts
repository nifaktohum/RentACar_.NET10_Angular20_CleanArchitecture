export interface RecentReservation {
  id: string;
  reservationNumber: string;
  customerName: string;
  customerType: string;
  vehiclePlate: string;
  vehicleBrandModel: string;
  plannedStartDate: string;
  plannedEndDate: string;
  totalPrice: number;
  status: string;
  createdAt: string;
}