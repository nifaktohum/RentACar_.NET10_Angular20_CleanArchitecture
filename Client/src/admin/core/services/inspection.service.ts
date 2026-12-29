// inspection.service.ts
import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { InspectionRequest } from '../models/inspection-form/InspectionRequest';
import { Result } from '../../../core/models/result.model';
import { environment } from '../../../environments/environment';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';

@Injectable({
  providedIn: 'root',
})
export class InspectionService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/Inspections`;

  /** Ekspertiz fotoğraf/video dosyasını sunucuya yükler. */
  uploadFile(
    file: File,
    documentNumber: string,
    vehicleInfo: string,
    isPickup: boolean
  ): Observable<Result<string>> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('documentNumber', documentNumber);
    formData.append('vehicleInfo', vehicleInfo);
    formData.append('isPickup', isPickup.toString());

    return this.http.post<Result<string>>(`${this.apiUrl}/upload`, formData);
  }

  /** Araç teslim (pickup) ekspertiz kaydı oluşturur. */
  createPickup(request: InspectionRequest): Observable<Result<string>> {
    return this.http.post<Result<string>>(`${this.apiUrl}/pickup`, request);
  }

  /** Araç iade (return) ekspertiz kaydı oluşturur. */
  createReturn(request: InspectionRequest): Observable<Result<string>> {
    return this.http.post<Result<string>>(`${this.apiUrl}/return`, request);
  }

  /** Kayıtlı bir ekspertiz fotoğrafını siler. */
  deletePhoto(photoId: string): Observable<Result<boolean>> {
    return this.http.delete<Result<boolean>>(`${this.apiUrl}/photo-delete/${photoId}`);
  }

  /** Henüz kayda bağlanmamış geçici yüklenmiş dosyayı siler. */
  deleteTempFile(url: string): Observable<Result<boolean>> {
    return this.http.delete<Result<boolean>>(`${this.apiUrl}/photo-temp-delete`, {
      params: { url }
    });
  }

  /** Kiralama teslim tutanağı PDF'ini indirir. */
  downloadRentalPickupPdf(rentalId: string): Observable<Blob> {
    return this.downloadPdf(`${this.apiUrl}/rental-pickup-pdf/${rentalId}`);
  }

  /** Kiralama iade tutanağı PDF'ini indirir. */
  downloadRentalReturnPdf(rentalId: string): Observable<Blob> {
    return this.downloadPdf(`${this.apiUrl}/rental-return-pdf/${rentalId}`);
  }

  /** Rezervasyon teslim tutanağı PDF'ini indirir. */
  downloadReservationPickupPdf(reservationId: string): Observable<Blob> {
    return this.downloadPdf(`${this.apiUrl}/reservation-pickup-pdf/${reservationId}`);
  }

  /** Rezervasyon iade tutanağı PDF'ini indirir. */
  downloadReservationReturnPdf(reservationId: string): Observable<Blob> {
    return this.downloadPdf(`${this.apiUrl}/reservation-return-pdf/${reservationId}`);
  }

  /**
   * Genel PDF indirme metodu — yanıtı Blob olarak döner.
   * Token header ile gönderildiği için window.open yerine blob + anchor indirme kullanılır.
   */
  downloadPdf(url: string): Observable<Blob> {
    return this.http.get(url, {
      responseType: 'blob',
      context: new HttpContext().set(BYPASS_INTERCEPTOR, true)
    });
  }
}