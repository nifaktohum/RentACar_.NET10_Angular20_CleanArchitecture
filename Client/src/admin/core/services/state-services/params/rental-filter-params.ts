export interface RentalFilterParams {
  pageNumber: number;
  pageSize: number;
  searchTerm: string | null;
  status: string | null;
  sort: string;
  // active mode: sadece Pending + Active (pickup yapılmış) kiralamalar
  activeOnly?: boolean;
}