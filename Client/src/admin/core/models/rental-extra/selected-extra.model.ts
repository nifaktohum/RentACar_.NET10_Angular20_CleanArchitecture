import { ExtraSummaryModel } from "../extra/extraSummary.model";



export interface SelectedExtra {
  extra: ExtraSummaryModel; // Seçilen ekstra hizmet/ürün özet bilgisi
  quantity: number;      // Seçilen ekstra adedi
  totalPrice: number;    // Gün sayısına, fiyat tipine ve adede göre hesaplanan toplam tutar
}