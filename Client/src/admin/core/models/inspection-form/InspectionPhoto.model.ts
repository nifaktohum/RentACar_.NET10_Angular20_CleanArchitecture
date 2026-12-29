export interface InspectionPhotoModel {
  id?: string;
  category: string;
  photoUrl: string;
  caption?: string | null;
  sortOrder: number;
}