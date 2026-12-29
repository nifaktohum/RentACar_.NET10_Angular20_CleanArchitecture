import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { BYPASS_INTERCEPTOR } from '../../../core/interceptors/error.interceptor';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class FileDownloadService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/Inspections`;




  /**
   * URL'den dosyayı blob olarak indirir ve tarayıcıda indirme başlatır.
   * Token header'da gittiği için window.open yerine blob + anchor kullanılır.
   * @param url Tam veya göreli endpoint URL'i
   * @param fileName İndirilecek dosyanın adı (ör: "Teslim_Tutanagi_RNT-2026-00011.pdf")
   */
  download(url: string, fileName: string): Observable<Blob> {
    return this.http
      .get( `${this.apiUrl}${url}`, {
        responseType: 'blob',
        context: new HttpContext().set(BYPASS_INTERCEPTOR, true),
      })
      .pipe(
        tap((blob) => {
          const objectUrl = URL.createObjectURL(blob);
          const link = document.createElement('a');
          link.href = objectUrl;
          link.download = fileName;
          document.body.appendChild(link);
          link.click();
          link.remove();
          setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
        })
      );
  }
}

/*
  - dosya indirip tarayıcıda otomatik olarak kaydetmek
*/
