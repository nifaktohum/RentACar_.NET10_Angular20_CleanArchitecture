import { DamageModel } from "./Damage.model";
import { InspectionPhotoModel } from "./InspectionPhoto.model";

export interface InspectionRequest {
  rentalId?: string | null;
  reservationId?: string | null;
  kilometer: number;
  fuelLevel: number;
  notes?: string | null;
  customerSignatureBase64?: string | null;
  videoUrl?: string | null;
  damages: DamageModel[];
  photos: InspectionPhotoModel[];
}