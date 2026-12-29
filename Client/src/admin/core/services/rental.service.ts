import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { CreateRentalRequest } from '../models/rental/rental-create.model';
import { Observable } from 'rxjs';
import { PagedResult, Result } from '../../../core/models/result.model';
import { Rental } from '../models/rental/rental.model';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';
import { RentalDetailModel } from '../models/rental/rental-detail.model';
import { RentalStatsModel } from '../models/rental/rental-stats.model';

@Injectable({
  providedIn: 'root',
})
export class RentalService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/Rentals`;

  // ==================== CREATE ====================
  create(request: CreateRentalRequest): Observable<Result<string>> {
    return this.http.post<Result<string>>(`${this.apiUrl}/create`, request, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  // ==================== COMPLETE ====================
  complete(rentalId: string, actualReturnAt: string, returnKilometer: number): Observable<Result<boolean>> {
    return this.http.post<Result<boolean>>(`${this.apiUrl}/complete/${rentalId}`, {
      rentalId,
      actualReturnAt,
      returnKilometer,
    }, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  // ==================== CANCEL ====================
  cancel(rentalId: string, reason: string): Observable<Result<boolean>> {
    return this.http.post<Result<boolean>>(`${this.apiUrl}/cancel/${rentalId}`, {
      rentalId,
      reason,
    }, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  // ==================== GET BY ID (Detay) ====================
  getById(id: string): Observable<Result<RentalDetailModel>> {
    return this.http.get<Result<RentalDetailModel>>(`${this.apiUrl}/get-by-id/${id}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  // ==================== GET ALL (Liste) ====================
  getAll(params: any): Observable<Result<PagedResult<Rental>>> {
    let httpParams = new HttpParams();
    Object.keys(params).forEach((key) => {
      if (params[key] !== null && params[key] !== undefined) {
        httpParams = httpParams.set(key, params[key]);
      }
    });
    return this.http.get<Result<PagedResult<Rental>>>(`${this.apiUrl}/get-all`, {
      params: httpParams,
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true) 
    });
  }

  // ==================== GET STATS ====================
  getStats(): Observable<Result<RentalStatsModel>> {
    return this.http.get<Result<RentalStatsModel>>(`${this.apiUrl}/get-stats`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }




}
