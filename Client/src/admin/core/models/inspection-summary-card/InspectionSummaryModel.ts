/** Reservation'dan gelen InspectionDto veya Rental'dan gelen RentalInspectionDto. */
export interface InspectionSummaryModel {
  id?: string;
  type?: string;
  kilometer: number;
  fuelLevel: number;
  notes?: string | null;
  customerSignatureBase64?: string | null;
  videoUrl?: string | null;
  damages?: DamageSummary[] | null;
  photos?: PhotoSummary[] | null;
  extras?: ExtraSummary[] | null;
}

export interface DamageSummary {
  location: string;
  severity: string;
  description?: string | null;
  photoUrl?: string | null;
  isPreExisting?: boolean;
  estimatedCost?: number | null;
}

export interface PhotoSummary {
  id?: string;
  category: string;
  photoUrl: string;
  caption?: string | null;
  sortOrder?: number;
}

export interface ExtraSummary {
  extraId?: string;
  productName?: string;
  name?: string;
  quantity: number;
  totalPrice?: number;
}
