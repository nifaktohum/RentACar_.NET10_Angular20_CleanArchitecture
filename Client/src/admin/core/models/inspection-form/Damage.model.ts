export interface DamageModel {
  location: string;
  severity: string;
  description?: string | null;
  photoUrl?: string | null;
  isPreExisting: boolean;
  estimatedCost?: number | null;
}
