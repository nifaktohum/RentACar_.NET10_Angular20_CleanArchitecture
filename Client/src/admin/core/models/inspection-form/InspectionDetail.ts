export interface InspectionDetail {
  id: string;
  type: 'Pickup' | 'Return';
  kilometer: number;
  fuelLevel: number;
  notes: string | null;
  customerSignatureBase64: string | null;
  videoUrl: string | null;
  damages: DamageDetail[];
  photos: PhotoDetail[];
}

export interface PhotoDetail {
  id: string;
  category: string;
  photoUrl: string;
  caption?: string | null;
  sortOrder: number;
}

export interface DamageDetail {
  location: string;
  severity: string;
  description?: string | null;
  photoUrl?: string | null;
  isPreExisting: boolean;
  estimatedCost?: number | null;
}