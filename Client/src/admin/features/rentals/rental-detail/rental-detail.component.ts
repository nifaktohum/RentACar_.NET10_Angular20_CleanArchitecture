import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { finalize } from 'rxjs/operators';
import { RentalService } from '../../../core/services/rental.service';
import { VehicleImageService } from '../../../core/services/vehicle-image.service';
import { CustomConfirmDialogService } from '../../../shared/services/custom-confirm-dialog.service';
import { RentalDetailModel } from '../../../core/models/rental/rental-detail.model';
import { ButtonModule } from 'primeng/button';
import { FormsModule } from '@angular/forms';
import { InputNumberModule } from 'primeng/inputnumber';
import { DialogModule } from 'primeng/dialog';
import { CardModule } from 'primeng/card';
import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { DividerModule } from 'primeng/divider';
import { TagModule } from 'primeng/tag';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { TextareaModule } from 'primeng/textarea';
import { InspectionSummaryCardComponent } from '../../../shared/components/inspection-summary-card/inspection-summary-card.component';

@Component({
  selector: 'app-rental-detail',
  imports: [
    ButtonModule,
    FormsModule,
    InputNumberModule,
    DialogModule,
    CardModule,
    CurrencyPipe,
    DividerModule,
    DatePipe,
    DecimalPipe,
    TagModule,
    InputTextModule,
    TooltipModule,
    TextareaModule,
    InspectionSummaryCardComponent
  ],
  templateUrl: './rental-detail.component.html',
  styleUrl: './rental-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class RentalDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private rentalService = inject(RentalService);
  public vehicleImageService = inject(VehicleImageService);
  private messageService = inject(MessageService);

  readonly rental = signal<RentalDetailModel | null>(null);
  readonly isLoading = signal<boolean>(false);
  // ✅ FIX #14: assets/ path
  readonly vehicleImageUrl = signal<string>('assets/no-image.jpg');

  readonly displayActionDialog = signal<boolean>(false);
  // ✅ FIX #1: sadece 'cancel' kullanılıyor
  readonly pendingAction = signal<'cancel' | null>(null);
  readonly isSubmitting = signal<boolean>(false);

  readonly cancelReasonInput = signal<string>('');

  // ✅ FIX #6: dead code kaldırıldı (returnKilometerInput, actualDateInput)

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.loadRental(id);
    } else {
      this.router.navigate(['/admin/rentals']);
    }
  }

  loadRental(id: string): void {
    this.isLoading.set(true);
    // ✅ FIX #3: finalize ile isLoading her durumda false
    this.rentalService.getById(id).pipe(
      finalize(() => this.isLoading.set(false))
    ).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.rental.set(res.data);
          this.loadVehicleImage(res.data.vehicleId);
        } else {
          // ✅ FIX #16: data null ise kullanıcıya bilgi ver
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: res.errorMessages?.[0] || 'Kiralama bilgileri alınamadı.'
          });
          this.router.navigate(['/admin/rentals']);
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Hata', detail: 'Kiralama yüklenemedi.' });
        this.router.navigate(['/admin/rentals']);
      }
    });
  }

  private loadVehicleImage(vehicleId: string): void {
    this.vehicleImageService.getImagesByVehicle(vehicleId).subscribe({
      next: (imgRes) => {
        if (imgRes.isSuccessful && imgRes.data && imgRes.data.length > 0) {
          const mainImage = imgRes.data.find(i => i.isMain) || imgRes.data[0];
          const url = this.vehicleImageService.getImageUrl(mainImage.imageUrl);
          if (url) {
            this.vehicleImageUrl.set(url);
          }
        }
      },
      error: () => {
        // ✅ FIX #15: console.error kaldırıldı, sessizce geç
      }
    });
  }

  // ==================== COMPUTED ====================
  // ✅ FIX #13: dead code kaldırıldı (hasPickupInspection, hasReturnInspection)

  readonly currentFlowState = computed<'pending-pickup' | 'active' | 'overdue' | 'completed' | 'cancelled'>(() => {
    const rent = this.rental();
    if (!rent) return 'pending-pickup';

    switch (rent.status) {
      case 'Cancelled': return 'cancelled';
      case 'Completed': return 'completed';
      case 'Overdue': return 'overdue';
      case 'Active': return 'active';
      case 'Pending': return 'pending-pickup';
      default: return 'pending-pickup';
    }
  });

  // ✅ FIX #5: getter yerine computed
  readonly displayStatusLabel = computed(() => {
    switch (this.currentFlowState()) {
      case 'pending-pickup': return 'Teslimata Hazır';
      case 'active': return 'Aktif (Kirada)';
      case 'overdue': return 'Gecikmiş İade';
      case 'completed': return 'Tamamlandı';
      case 'cancelled': return 'İptal Edildi';
    }
  });

  readonly displayStatusSeverity = computed<'success' | 'info' | 'warn' | 'danger' | 'secondary'>(() => {
    switch (this.currentFlowState()) {
      case 'pending-pickup': return 'warn';
      case 'active': return 'info';
      case 'overdue': return 'danger';
      case 'completed': return 'success';
      case 'cancelled': return 'secondary';
    }
  });

  // ==================== NAVIGATION ====================
  goToPickupInspection(): void {
    const rent = this.rental();
    if (rent) {
      this.router.navigate(['/admin/inspections', rent.id, 'pickup'], {
        queryParams: { type: 'rental' }
      });
    }
  }

  goToReturnInspection(): void {
    const rent = this.rental();
    if (rent) {
      this.router.navigate(['/admin/inspections', rent.id, 'return'], {
        queryParams: { type: 'rental' }
      });
    }
  }

  // ==================== DIALOG ====================
  openActionDialog(action: 'complete' | 'cancel'): void {
    if (action === 'complete') {
      this.goToReturnInspection();
      return;
    }

    this.cancelReasonInput.set('');
    this.pendingAction.set(action);
    this.displayActionDialog.set(true);
  }

  confirmAction(): void {
    const rent = this.rental();
    const action = this.pendingAction();
    if (!rent || !action) return;

    this.isSubmitting.set(true);

    switch (action) {
      case 'cancel': {
        // ✅ FIX #9: signal bir kez okunuyor
        const reason = this.cancelReasonInput().trim();
        if (!reason) {
          this.messageService.add({
            severity: 'warn',
            summary: 'Uyarı',
            detail: 'Lütfen iptal sebebi girin.'
          });
          this.isSubmitting.set(false);
          return;
        }

        this.rentalService.cancel(rent.id, reason).subscribe({
          next: (result) => this.handleSuccess(result),
          error: (err) => this.handleError(err),
          complete: () => this.isSubmitting.set(false)
        });
        break;
      }
      // ✅ FIX #2: default case
      default:
        this.isSubmitting.set(false);
        break;
    }
  }

  private handleSuccess(result: any): void {
    if (result.isSuccessful) {
      this.messageService.add({
        severity: 'success',
        summary: 'Başarılı',
        detail: 'İşlem başarıyla tamamlandı.'
      });
      this.displayActionDialog.set(false);

      const rent = this.rental();
      if (rent) {
        this.loadRental(rent.id);
      }
    } else {
      // ✅ FIX #4: isSuccessful false ise kullanıcıya bilgi ver
      this.messageService.add({
        severity: 'error',
        summary: 'Hata',
        detail: result.errorMessages?.[0] || 'İşlem başarısız.'
      });
    }
  }

  private handleError(err: any): void {
    this.messageService.add({
      severity: 'error',
      summary: 'Hata',
      detail: err?.error?.errorMessages?.[0] || 'İşlem başarısız.'
    });
  }

  goBack(): void {
    this.router.navigate(['/admin/rentals']);
  }

  getActionLabel(action: string | null): string {
    switch (action) {
      case 'complete': return 'Aracı İade Al';
      case 'cancel': return 'Kiralamayı İptal Et';
      default: return 'İşlem Yap';
    }
  }
}