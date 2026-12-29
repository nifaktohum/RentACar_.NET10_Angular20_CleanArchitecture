import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { BreadcrumbService } from '../../../core/services/breadcrumb.service';
import { ReservationService } from '../../../core/services/reservation.service';
import { ReservationStateService } from '../../../core/services/state-services/reservation-state.service';
import { CustomConfirmDialogService } from '../../../shared/services/custom-confirm-dialog.service';
import { ReservationStats } from '../../../core/models/reservations/reservation-stats.model';
import { Reservation } from '../../../core/models/reservations/reservation.model';
import { BreadCrumbModel } from '../../../core/models/breadcrumb';

type ReservationStatusKey = 'PendingPayment' | 'Confirmed' | 'Active' | 'Completed' | 'Cancelled' | 'Expired' | 'NoShow';
type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

@Component({
  selector: 'app-reservations-active',
  imports: [
    TagModule,
    CurrencyPipe,
    DatePipe,
    TableModule,
    ButtonModule,
    SelectModule,
    FormsModule,
    CardModule,
    InputTextModule,
    TooltipModule,
    DialogModule,
  ],
  templateUrl: './reservations-active.component.html',
  styleUrl: './reservations-active.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class ReservationsActiveComponent implements OnInit {
  private reservationService = inject(ReservationService);
  private stateService = inject(ReservationStateService);
  private messageService = inject(MessageService);
  private confirmDialog = inject(CustomConfirmDialogService);
  private breadcrumbService = inject(BreadcrumbService);
  private router = inject(Router);

  readonly ACTIVE_STATUSES = ['PendingPayment', 'Confirmed', 'Active'] as const;

  readonly reservations = signal<Reservation[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);

  readonly filterSearch = this.stateService.filterSearch;
  readonly paymentFilter = this.stateService.paymentFilter;
  readonly pageIndex = this.stateService.pageIndex;
  readonly pageSize = this.stateService.pageSize;
  readonly sortField = this.stateService.sortField;
  readonly sortOrder = this.stateService.sortOrder;

  readonly stats = signal<ReservationStats | null>(null);

  readonly statusOptions: { label: string; value: string | null }[] = [
    { label: 'Tümü (Aktif Süreç)', value: null },
    { label: 'Kaporası Alınmış', value: 'deposit' },
    { label: 'Tam Ödemesi Alınmış', value: 'full' },
    { label: 'Kirada', value: 'active' },
  ];

  readonly statusLabels: Record<ReservationStatusKey, string> = {
    PendingPayment: 'Ödeme Bekliyor',
    Confirmed: 'Onaylandı',
    Active: 'Kirada',
    Completed: 'Tamamlandı',
    Cancelled: 'İptal Edildi',
    Expired: 'Süresi Doldu',
    NoShow: 'Gelmedi'
  };

  readonly statusSeverities: Record<ReservationStatusKey, TagSeverity> = {
    PendingPayment: 'warn',
    Confirmed: 'info',
    Active: 'info',
    Completed: 'success',
    Cancelled: 'danger',
    Expired: 'secondary',
    NoShow: 'danger'
  };

  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    { title: 'Rezervasyonlar', url: '/admin/reservations', icon: 'ri-calendar-check-line', isActive: false },
    { title: 'Aktif Rezervasyonlar', url: '/admin/reservations/active', icon: 'ri-radar-line', isActive: true }
  ]);

  ngOnInit(): void {
    this.breadcrumbService.reset(this.breadcrumbs());
    this.stateService.activateActiveMode();
    this.loadStats();
    this.loadReservations();
  }

  loadReservations(): void {
    this.isLoading.set(true);
    const params = this.stateService.filterParams();

    this.reservationService.getAll(params).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.reservations.set(res.data.items || []);
          this.totalCount.set(res.data.totalCount || 0);
        }
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Aktif rezervasyonlar yüklenemedi.'
        });
        console.error(err);
      },
      complete: () => this.isLoading.set(false)
    });
  }

  onFilterChange(): void {
    this.stateService.resetPage();
    this.loadReservations();
  }

  onResetFilters(): void {
    this.stateService.resetFilters();
    this.loadReservations();
  }

  onPageChange(event: TablePageEvent): void {
    const newPageSize = event.rows;
    if (newPageSize !== this.pageSize()) {
      this.pageSize.set(newPageSize);
      this.pageIndex.set(1);
    } else {
      this.pageIndex.set(event.first / event.rows + 1);
    }
    this.loadReservations();
  }

  onSort(event: any): void {
    if (event.field) {
      this.sortField.set(event.field);
      this.sortOrder.set(event.order);
      this.stateService.resetPage();
      this.loadReservations();
    }
  }

  // ==================== DURUM ÇÖZÜMLEME ====================
  private hasPickupInspection(res: Reservation): boolean {
    return (res as any).hasPickupInspection ?? (res as any).pickupInspection != null;
  }

  private hasReturnInspection(res: Reservation): boolean {
    return (res as any).hasReturnInspection ?? (res as any).returnInspection != null;
  }

  resolveStatus(res: Reservation): ReservationStatusKey {
    if (res.status === 'Cancelled' || res.status === 'Expired' || res.status === 'NoShow' || res.status === 'Completed') {
      return res.status as ReservationStatusKey;
    }

    if (this.hasReturnInspection(res)) {
      return 'Completed';
    }

    if (res.status === 'PendingPayment') {
      return 'PendingPayment';
    }

    // Confirmed / Active
    if (this.hasPickupInspection(res)) {
      return 'Active';
    }

    return res.status as ReservationStatusKey;
  }

  getReservationStatusLabel(res: Reservation): string {
    const status = this.resolveStatus(res);
    return this.statusLabels[status] || status;
  }

  getReservationStatusSeverity(res: Reservation): TagSeverity {
    const status = this.resolveStatus(res);
    return this.statusSeverities[status] || 'secondary';
  }

  // ==================== İSTATİSTİK ====================
  getStatusCount(key: string): number {
    const s = this.stats();
    if (!s) return 0;

    switch (key) {
      case 'deposit': return s.depositOnlyCount;
      case 'full': return s.fullPaidCount;
      case 'active': return s.activeCount;
      default: return 0;
    }
  }

  getActiveTotalCount(): number {
    const s = this.stats();
    if (!s) return 0;
    return s.depositOnlyCount + s.fullPaidCount + s.activeCount;
  }

  loadStats(): void {
    this.reservationService.getStats().subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.stats.set(res.data);
        }
      },
      error: (err) => console.error('Stats yüklenemedi:', err)
    });
  }

  navigateToDetail(reservation: Reservation): void {
    this.router.navigate(['/admin/reservations/detail', reservation.id]);
  }

  // ==================== ARAÇ TESLİM ET (Yönlendirme) ====================
  openActivateDialog(reservation: Reservation): void {
    this.router.navigate(['/admin/inspections', reservation.id, 'pickup'], {
      queryParams: { type: 'reservation' }
    });
  }

  // ==================== İADE AL (Yönlendirme) ====================
  openCompleteDialog(reservation: Reservation): void {
    this.router.navigate(['/admin/inspections', reservation.id, 'return'], {
      queryParams: { type: 'reservation' }
    });
  }

  // ==================== İPTAL ====================
  cancelReservation(reservation: Reservation): void {
    this.confirmDialog.showConfirm(
      'Rezervasyon İptali',
      `"${reservation.reservationNumber}" numaralı rezervasyonu iptal etmek istediğinize emin misiniz?`,
      () => {
        this.reservationService.cancel(reservation.id, 'Admin tarafından iptal edildi.').subscribe({
          next: (res) => {
            if (res.isSuccessful) {
              this.messageService.add({
                severity: 'success',
                summary: 'Başarılı',
                detail: 'Rezervasyon iptal edildi.'
              });
              this.loadReservations();
              this.loadStats();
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
      undefined,
      'Evet, İptal Et',
      'Vazgeç',
      'p-button-danger'
    );
  }

  ngOnDestroy(): void {
    this.stateService.deactivateActiveMode();
  }
}