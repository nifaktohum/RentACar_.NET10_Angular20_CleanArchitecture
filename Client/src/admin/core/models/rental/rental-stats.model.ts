// export interface RentalStatsModel {
//   pendingCount: number;   // Onay bekleyen veya henüz teslim edilmemiş rezervasyon/kiralama sayısı
//   activeCount: number;    // Şu an araç teslim edilmiş, devam eden aktif kiralama sayısı
//   overdueCount: number;
//   completedCount: number; // İade/hasar kontrolü tamamlanıp sorunsuz kapanan kiralama sayısı
//   cancelledCount: number; // İptal edilen veya süresi dolup düşen kiralama/rezervasyon sayısı
//   totalCount: number;     // Filtre/kapsamdaki toplam kayıt sayısı (genelde diğerlerinin toplamı)
// }
export interface RentalStatsModel {
  totalCount: number;
  pendingCount: number;
  activeCount: number;
  overdueCount: number;
  completedCount: number;
  cancelledCount: number;
}