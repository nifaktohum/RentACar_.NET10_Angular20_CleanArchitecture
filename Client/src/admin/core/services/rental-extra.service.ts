import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Observable } from 'rxjs';
import { Result } from '../../../core/models/result.model';
import { RentalExtra } from '../models/rental-extra/rental-extra.model';
import { CreateRentalExtra } from '../models/rental/rental-create.model';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';

@Injectable({
  providedIn: 'root',
})
export class RentalExtraService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/rentals`;

  
  // * Kiralama ID'sine göre tüm ekstraları getirir
  getByRentalId(rentalId: string): Observable<Result<RentalExtra[]>> {
    return this.http.get<Result<RentalExtra[]>>(`${this.baseUrl}/extras/${rentalId}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  
  // * Kiralama'ya extra ekler
  addExtra(rentalId: string, data: CreateRentalExtra): Observable<Result<RentalExtra>> {
    return this.http.post<Result<RentalExtra>>(`${this.baseUrl}/extras/${rentalId}`, data, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  
  // * Kiralama'dan extra kaldırır
  removeExtra(rentalId: string, extraId: string): Observable<Result<boolean>> {
    return this.http.delete<Result<boolean>>(`${this.baseUrl}/${rentalId}/extras/${extraId}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  
  // * Kiralama'daki extra miktarını günceller
  updateExtraQuantity(rentalId: string, extraId: string, quantity: number): Observable<Result<RentalExtra>> {
    return this.http.put<Result<RentalExtra>>(
      `${this.baseUrl}/${rentalId}/extras/${extraId}`,
      { quantity }, {
        context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
      }
    );
  }

  
  // * Kiralama'daki extra'ların toplam fiyatını getirir
  getTotalPrice(rentalId: string): Observable<Result<number>> {
    return this.http.get<Result<number>>(`${this.baseUrl}/${rentalId}/extras/total`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }
}
