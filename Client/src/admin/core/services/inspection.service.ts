import { inject, Injectable } from '@angular/core';
import { InspectionRequest } from '../models/inspection-form/InspectionRequest';
import { Observable } from 'rxjs';
import { Result } from '../../../core/models/result.model';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class InspectionService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/api/Inspections`;

  
  createPickup(request: InspectionRequest): Observable<Result<string>> {
    return this.http.post<Result<string>>(`${this.apiUrl}/pickup`, request);
  }

  createReturn(request: InspectionRequest): Observable<Result<string>> {
    return this.http.post<Result<string>>(`${this.apiUrl}/return`, request);
  }
}
