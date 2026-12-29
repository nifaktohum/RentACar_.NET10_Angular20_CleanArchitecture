import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Result } from '../../../core/models/result.model';
import { CreateExtraRequest } from '../models/extra/createExtraRequest';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';

import { UpdateExtraRequestModel } from '../models/extra/updateExtraRequest.model';
import { ExtraSummaryModel } from '../models/extra/extraSummary.model';
import { ExtraModel } from '../models/extra/extra.model';

@Injectable({
  providedIn: 'root',
})
export class ExtraService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/extra`;


  // ==================================================
  // ==================== QUERY =======================

  //  * Tüm extra'ları getirir (Özet liste)
  getAll(): Observable<Result<ExtraSummaryModel[]>> {
    return this.http.get<Result<ExtraSummaryModel[]>>(`${this.baseUrl}/extra-all`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * ID'ye göre extra getirir (Detay)
  getById(id: string): Observable<Result<ExtraModel>> {
    return this.http.get<Result<ExtraModel>>(`${this.baseUrl}/extra-by-id/${id}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  // * Kategoriye göre extra'ları getirir
  getByCategory(category: number): Observable<Result<ExtraSummaryModel[]>> {
    return this.http.get<Result<ExtraSummaryModel[]>>(`${this.baseUrl}/extra-by-category/${category}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * Fiyat tipine göre extra'ları getirir
  getByPriceType(priceType: number): Observable<Result<ExtraSummaryModel[]>> {
    return this.http.get<Result<ExtraSummaryModel[]>>(`${this.baseUrl}/extra-by-priceType/${priceType}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * Stokta olan extra'ları getirir
  getInStock(): Observable<Result<ExtraSummaryModel[]>> {
    return this.http.get<Result<ExtraSummaryModel[]>>(`${this.baseUrl}/extra-in-stock`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }


  //  * Önerilen extra'ları getirir
  getRecommended(): Observable<Result<ExtraSummaryModel[]>> {
    return this.http.get<Result<ExtraSummaryModel[]>>(`${this.baseUrl}/extra-recommended`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  // ==================================================
  // ==================== COMMANDS ====================

  //  * Yeni extra oluşturur
  create(data: CreateExtraRequest): Observable<Result<ExtraModel>> {
    return this.http.post<Result<ExtraModel>>(`${this.baseUrl}/extra-create`, data, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * Extra günceller
  update(data: UpdateExtraRequestModel): Observable<Result<ExtraModel>> {
    return this.http.put<Result<ExtraModel>>(`${this.baseUrl}/extra-update`, data, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * Extra siler (Soft Delete)
  delete(id: string): Observable<Result<boolean>> {
    return this.http.delete<Result<boolean>>(`${this.baseUrl}/extra-delete/${id}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }

  //  * Extra aktif/pasif durumunu değiştirir
  toggleStatus(id: string): Observable<Result<boolean>> {
    return this.http.patch<Result<boolean>>(`${this.baseUrl}/toggle-status/${id}`, {
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }





}
