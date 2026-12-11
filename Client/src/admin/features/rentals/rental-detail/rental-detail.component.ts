import { ChangeDetectionStrategy, Component, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { RentalService } from '../../../core/services/rental.service';
import { VehicleImageService } from '../../../core/services/vehicle-image.service';
import { CustomConfirmDialogService } from '../../../shared/services/custom-confirm-dialog.service';
import { RentalDetail } from '../../../core/models/rental/rental-detail.model';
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
    TextareaModule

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
  private confirmDialog = inject(CustomConfirmDialogService);

  // Signals
  readonly rental = signal<RentalDetail | null>(null);
  readonly isLoading = signal<boolean>(false);
  readonly vehicleImageUrl = signal<string>('images/no-image.jpg');


  // Dialog State
  readonly displayActionDialog = signal<boolean>(false);
  readonly pendingAction = signal<'complete' | 'cancel' | null>(null);
  readonly isSubmitting = signal<boolean>(false);

  // Form Inputs
  readonly cancelReasonInput = signal<string>('');
  returnKilometerInput: number | null = null;
  actualDateInput:string = ''; // İade için tarih/saat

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
    this.rentalService.getById(id).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.rental.set(res.data);
          this.loadVehicleImage(res.data.vehicleId);
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Hata', detail: 'Kiralama yüklenemedi.' });
        this.router.navigate(['/admin/rentals']);
      },
      complete: () => this.isLoading.set(false)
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
      error: (err) => {
        console.error('Araç resmi yüklenemedi:', err);
      }
    });
  }

  // ==================== DIALOG AÇMA ====================
  openActionDialog(action: 'complete' | 'cancel'): void {
    // ✅ İade işlemi -> Yeni Ekspertiz sayfasına yönlendir
    if (action === 'complete') {
      const rent = this.rental();
      if (rent) {
        this.router.navigate(['/admin/inspections', rent.id, 'return'], {
          queryParams: { type: 'rental' }
        });
      }
      return;
    }

    // İptal işlemi -> Mevcut dialog'u aç
    this.pendingAction.set(action);
    this.cancelReasonInput.set('');
    this.displayActionDialog.set(true);
  }

  // ==================== ONAYLA ====================
  confirmAction(): void {
    const rent = this.rental();
    const action = this.pendingAction();
    if (!rent || !action) return;

    this.isSubmitting.set(true);

    switch (action) {
      // 1. ARACI İADE AL (Completed)
      case 'complete':
        if (!this.returnKilometerInput || this.returnKilometerInput < 0) {
          this.messageService.add({
            severity: 'warn',
            summary: 'Uyarı',
            detail: 'Lütfen geçerli bir kilometre girin.'
          });
          this.isSubmitting.set(false);
          return;
        }

        this.rentalService.complete(
          rent.id,
          this.actualDateInput,
          this.returnKilometerInput
        ).subscribe({
          next: (result) => this.handleSuccess(result),
          error: (err) => this.handleError(err),
          complete: () => this.isSubmitting.set(false)
        });
        break;

      // 2. İPTAL ET (Cancelled)
      case 'cancel':
        if (!this.cancelReasonInput().trim()) {
          this.messageService.add({
            severity: 'warn',
            summary: 'Uyarı',
            detail: 'Lütfen iptal sebebi girin.'
          });
          this.isSubmitting.set(false);
          return;
        }

        this.rentalService.cancel(rent.id, this.cancelReasonInput()).subscribe({
          next: (result) => this.handleSuccess(result),
          error: (err) => this.handleError(err),
          complete: () => this.isSubmitting.set(false)
        });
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
    }
  }

  private handleError(err: any): void {
    this.messageService.add({
      severity: 'error',
      summary: 'Hata',
      detail: err?.error?.errorMessages?.[0] || 'İşlem başarısız.'
    });
  }

  // ==================== YARDIMCILAR ====================
  goBack(): void {
    this.router.navigate(['/admin/rentals']);
  }

  getStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
      case 'Active': return 'info';
      case 'Completed': return 'success';
      case 'Cancelled': return 'danger';
      default: return 'secondary';
    }
  }

  getStatusLabel(status: string): string {
    const labels: Record<string, string> = {
      'Active': 'Aktif (Kirada)',
      'Completed': 'Tamamlandı',
      'Cancelled': 'İptal Edildi',
    };
    return labels[status] || status;
  }

  getActionLabel(action: string | null): string {
    switch (action) {
      case 'complete': return 'Aracı İade Al';
      case 'cancel': return 'Kiralamayı İptal Et';
      default: return 'İşlem Yap';
    }
  }

}
