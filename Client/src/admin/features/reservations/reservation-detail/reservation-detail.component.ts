import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';

import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DividerModule } from 'primeng/divider';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { FormsModule } from '@angular/forms';
import { TooltipModule } from 'primeng/tooltip';

import { ReservationDetail } from '../../../core/models/reservations/reservation-detail.model';
import { ReservationService } from '../../../core/services/reservation.service';
import { VehicleImageService } from '../../../core/services/vehicle-image.service';
import { CustomConfirmDialogService } from '../../../shared/services/custom-confirm-dialog.service';
import { TextareaModule } from 'primeng/textarea';
import { InspectionSummaryCardComponent } from '../../../shared/components/inspection-summary-card/inspection-summary-card.component';

@Component({
  selector: 'app-reservation-detail',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    CurrencyPipe,
    FormsModule,
    CardModule,
    ButtonModule,
    TagModule,
    DividerModule,
    DialogModule,
    InputTextModule,
    InputNumberModule,
    TooltipModule,
    TextareaModule,
    InspectionSummaryCardComponent
],
  templateUrl: './reservation-detail.component.html',
  styleUrl: './reservation-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ReservationDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private reservationService = inject(ReservationService);
  public vehicleImageService = inject(VehicleImageService);
  private messageService = inject(MessageService);
  private confirmDialog = inject(CustomConfirmDialogService);

  readonly reservation = signal<ReservationDetail | null>(null);
  readonly isLoading = signal<boolean>(false);
  readonly vehicleImageUrl = signal<string>('assets/no-image.jpg');

  readonly displayActionDialog = signal<boolean>(false);
  readonly pendingAction = signal<'deposit' | 'fullPayment' | 'activate' | 'complete' | null>(null);
  readonly isSubmitting = signal<boolean>(false);

  readonly displayInspectionForm = signal<boolean>(false);
  readonly inspectionMode = signal<'pickup' | 'return'>('pickup');

  paymentIdInput = '';
  returnKilometerInput: number | null = null;
  actualDateInput = new Date();

  // ---------------------- // ---------------------- //

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.loadReservation(id);
    } else {
      this.router.navigate(['/admin/reservations']);
    }
  }

  loadReservation(id: string): void {
    this.isLoading.set(true);
    this.reservationService.getById(id).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.reservation.set(res.data);
          this.loadVehicleImage(res.data.vehicleId);
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Hata', detail: 'Rezervasyon yüklenemedi.' });
        this.router.navigate(['/admin/reservations']);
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

  // ==================== GETTER'LAR ====================
  get hasPickupInspection(): boolean {
    const res = this.reservation();
    if (!res) return false;
    return (res as any).hasPickupInspection ?? (res.pickupInspection != null);
  }

  get hasReturnInspection(): boolean {
    const res = this.reservation();
    if (!res) return false;
    return (res as any).hasReturnInspection ?? (res.returnInspection != null);
  }

  /**
   * Akış durumları:
   * - pending-payment: Ödeme bekleniyor (depozito veya tam ödeme, hiç ödeme yok)
   * - pending-deposit: Kapora alındı, tam ödeme bekleniyor (24 saat içinde)
   * - pending-pickup: Tam ödeme alındı, teslimat bekleniyor
   * - active: Araç teslim edildi (kirada)
   * - completed: Araç iade alındı
   * - cancelled: İptal / Expired / NoShow
   */
  get currentFlowState():
    'pending-payment' | 'pending-deposit' | 'pending-pickup' | 'active' | 'completed' | 'cancelled' | 'other' {

    const res = this.reservation();
    if (!res) return 'other';

    if (res.status === 'Cancelled' || res.status === 'Expired' || res.status === 'NoShow') {
      return 'cancelled';
    }
    if (res.status === 'Completed' || this.hasReturnInspection) {
      return 'completed';
    }
    if (res.status === 'PendingPayment') {
      return 'pending-payment';
    }

    // Confirmed veya Active
    if (this.hasPickupInspection) {
      return 'active';
    }

    // Confirmed ama pickup yok
    if (res.fullPaymentPaid) {
      return 'pending-pickup';
    }

    // Confirmed ama fullPaymentPaid false -> kapora alındı, tam ödeme bekleniyor
    if (res.depositPaid) {
      return 'pending-deposit';
    }

    // Confirmed ama hiç ödeme yok (beklenmez ama fallback)
    return 'pending-payment';
  }

  get displayStatusLabel(): string {
    switch (this.currentFlowState) {
      case 'pending-payment': return 'Ödeme Bekliyor';
      case 'pending-deposit': return 'Kapora Alındı';
      case 'pending-pickup': return 'Teslimata Hazır';
      case 'active': return 'Kirada';
      case 'completed': return 'Tamamlandı';
      case 'cancelled': return this.getStatusLabel(this.reservation()?.status || '');
      default: return this.getStatusLabel(this.reservation()?.status || '');
    }
  }

  get displayStatusSeverity(): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (this.currentFlowState) {
      case 'pending-payment': return 'warn';
      case 'pending-deposit': return 'warn';
      case 'pending-pickup': return 'info';
      case 'active': return 'success';
      case 'completed': return 'success';
      case 'cancelled': return 'danger';
      default: return 'secondary';
    }
  }

  // ==================== NAVIGATION ====================
  goToPickupInspection(): void {
    const res = this.reservation();
    if (res) {
      this.router.navigate(['/admin/inspections', res.id, 'pickup'], {
        queryParams: { type: 'reservation' }
      });
    }
  }

  goToReturnInspection(): void {
    const res = this.reservation();
    if (res) {
      this.router.navigate(['/admin/inspections', res.id, 'return'], {
        queryParams: { type: 'reservation' }
      });
    }
  }

  // ==================== DIALOG ====================
  openActionDialog(action: 'deposit' | 'fullPayment' | 'activate' | 'complete'): void {
    if (action === 'activate') {
      this.goToPickupInspection();
      return;
    }

    if (action === 'complete') {
      this.goToReturnInspection();
      return;
    }

    this.pendingAction.set(action);
    this.paymentIdInput = 'MOCK-PAYMENT-' + Math.floor(Math.random() * 10000);
    this.displayActionDialog.set(true);
  }

  confirmAction(): void {
    const res = this.reservation();
    const action = this.pendingAction();
    if (!res || !action) return;

    this.isSubmitting.set(true);

    switch (action) {
      case 'deposit':
        this.reservationService.payDeposit(res.id, this.paymentIdInput).subscribe({
          next: (result) => this.handleSuccess(result),
          error: (err) => this.handleError(err),
          complete: () => this.isSubmitting.set(false)
        });
        break;

      case 'fullPayment':
        this.reservationService.payFullPayment(res.id, this.paymentIdInput).subscribe({
          next: (result) => this.handleSuccess(result),
          error: (err) => this.handleError(err),
          complete: () => this.isSubmitting.set(false)
        });
        break;
    }
  }

  private handleSuccess(result: any): void {
    if (result.isSuccessful) {
      this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'İşlem başarıyla tamamlandı.' });
      this.displayActionDialog.set(false);

      const res = this.reservation();
      if (res) {
        this.loadReservation(res.id);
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

  cancelReservation(): void {
    const res = this.reservation();
    if (!res) return;

    this.confirmDialog.showConfirm(
      'Rezervasyon İptali',
      `"${res.reservationNumber}" numaralı rezervasyonu iptal etmek istediğinize emin misiniz?`,
      () => {
        this.reservationService.cancel(res.id, 'Admin tarafından detay sayfasından iptal edildi.').subscribe({
          next: (result) => {
            if (result.isSuccessful) {
              this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'Rezervasyon iptal edildi.' });
              this.loadReservation(res.id);
            }
          },
          error: (err) => {
            this.messageService.add({
              severity: 'error',
              summary: 'Hata',
              detail: err?.error?.errorMessages?.[0] || 'İptal edilemedi.'
            });
          }
        });
      },
      undefined, 'Evet, İptal Et', 'Vazgeç', 'p-button-danger'
    );
  }

  goBack(): void {
    this.router.navigate(['/admin/reservations']);
  }

  getStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
      case 'PendingPayment': return 'warn';
      case 'Confirmed': return 'info';
      case 'Active': return 'success';
      case 'Completed': return 'success';
      case 'Expired': return 'secondary';
      case 'NoShow': return 'danger';
      case 'Cancelled': return 'danger';
      default: return 'secondary';
    }
  }

  getStatusLabel(status: string): string {
    const labels: Record<string, string> = {
      'PendingPayment': 'Ödeme Bekliyor',
      'Confirmed': 'Onaylandı',
      'Active': 'Kirada',
      'Completed': 'Tamamlandı',
      'Expired': 'Süresi Doldu',
      'NoShow': 'Gelmedi',
      'Cancelled': 'İptal Edildi'
    };
    return labels[status] || status;
  }

  getActionLabel(action: string | null): string {
    switch (action) {
      case 'deposit': return 'Depozito Ödemesi Al';
      case 'fullPayment': return 'Tam Ödeme Al';
      case 'activate': return 'Aracı Teslim Et';
      case 'complete': return 'Aracı İade Al';
      default: return 'İşlem Yap';
    }
  }
}