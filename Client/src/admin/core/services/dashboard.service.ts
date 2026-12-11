import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Observable } from 'rxjs';
import { Result } from '../../../core/models/result.model';
import { DashboardStats } from '../models/dashboard/DashboardStats';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';
import { RecentReservation } from '../models/dashboard/RecentReservation';
import { UpcomingReturn } from '../models/dashboard/UpcomingReturn';
import { VehicleStatusDistribution } from '../models/dashboard/VehicleStatusDistribution';

@Injectable({
  providedIn: 'root',
})
export class DashboardService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Dashboard`;


  // 1. İstatistik Kartları
  getStats(): Observable<Result<DashboardStats>> {
    return this.http.get<Result<DashboardStats>>(`${this.apiUrl}/summary`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true),
    });
  }

  // 2. Son Rezervasyonlar
  getRecentReservations(): Observable<Result<RecentReservation[]>> {
    return this.http.get<Result<RecentReservation[]>>(`${this.apiUrl}/recent-reservations`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true),
    });
  }

  // 3. Yaklaşan Teslimler
  getUpcomingReturns(): Observable<Result<UpcomingReturn[]>> {
    return this.http.get<Result<UpcomingReturn[]>>(`${this.apiUrl}/upcoming-returns`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true),
    });
  }

  // 4. Araç Durum Dağılımı
  getVehicleStatusDistribution(): Observable<Result<VehicleStatusDistribution[]>> {
    return this.http.get<Result<VehicleStatusDistribution[]>>(`${this.apiUrl}/vehicle-status-distribution`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true),
    });
  }
}
