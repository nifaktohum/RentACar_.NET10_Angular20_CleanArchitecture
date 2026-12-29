// reservations.component.ts
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { finalize } from 'rxjs/operators';
import { BreadcrumbService } from '../../core/services/breadcrumb.service';
import { ReservationService } from '../../core/services/reservation.service';
import { ReservationStateService } from '../../core/services/state-services/reservation-state.service';
import { CustomConfirmDialogService } from '../../shared/services/custom-confirm-dialog.service';
import { Reservation } from '../../core/models/reservations/reservation.model';
import { BreadCrumbModel } from '../../core/models/breadcrumb';
import { ReservationStats } from '../../core/models/reservations/reservation-stats.model';
import { TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { FormsModule } from '@angular/forms';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';

type ReservationStatusKey = 'PendingPayment' | 'Confirmed' | 'Active' | 'Completed' | 'Cancelled' | 'Expired' | 'NoShow';
type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

@Component({
  selector: 'app-reservations',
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
  ],
  templateUrl: './reservations.component.html',
  styleUrl: './reservations.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class ReservationsComponent implements OnInit {
  // ==================== SERVİSLER ====================
  private reservationService = inject(ReservationService);
  private stateService = inject(ReservationStateService);
  private messageService = inject(MessageService);
  private confirmDialog = inject(CustomConfirmDialogService);
  private breadcrumbService = inject(BreadcrumbService);
  private router = inject(Router);

  // ==================== STATE SİNYALLERİ ====================
  readonly reservations = signal<Reservation[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);

  readonly filterSearch = this.stateService.filterSearch;
  readonly selectedStatus = this.stateService.selectedStatus;
  readonly pageIndex = this.stateService.pageIndex;
  readonly pageSize = this.stateService.pageSize;
  readonly sortField = this.stateService.sortField;
  readonly sortOrder = this.stateService.sortOrder;

  readonly stats = signal<ReservationStats | null>(null);
  readonly isLoadingStats = signal<boolean>(false);

  // ==================== SABİTLER / SEÇENEKLER ====================
  readonly statusOptions: { label: string; value: string | null }[] = [
    { label: 'Tümü', value: null },
    { label: 'Ödeme Bekliyor', value: 'PendingPayment' },
    { label: 'Onaylandı', value: 'Confirmed' },
    { label: 'Aktif (Teslim Edildi)', value: 'Active' },
    { label: 'Tamamlandı', value: 'Completed' },
    { label: 'Süresi Doldu', value: 'Expired' },
    { label: 'İptal Edildi', value: 'Cancelled' }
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
    { title: 'Rezervasyonlar', url: '/admin/reservations', icon: 'ri-calendar-check-line', isActive: true }
  ]);

  // ✅ FIX #7: computed ile stats sayıları
  readonly confirmedCount = computed(() => this.getStatusCount('Confirmed'));
  readonly pendingPaymentCount = computed(() => this.getStatusCount('PendingPayment'));
  readonly activeCount = computed(() => this.getStatusCount('Active'));

  // ==================== LIFECYCLE ====================
  ngOnInit(): void {
    this.breadcrumbService.reset(this.breadcrumbs());
    this.loadStats();
    this.loadReservations();
  }

  // ==================== VERİ YÜKLEME ====================
  loadReservations(): void {
    this.isLoading.set(true);
    const params = this.stateService.filterParams();

    // ✅ FIX #1: finalize ile isLoading her durumda false
    this.reservationService.getAll(params).pipe(
      finalize(() => this.isLoading.set(false))
    ).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.reservations.set(res.data.items || []);
          this.totalCount.set(res.data.totalCount || 0);
        } else {
          // ✅ FIX #5: isSuccessful false ise sessiz kalma
          this.reservations.set([]);
          this.totalCount.set(0);
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: res.errorMessages?.[0] || 'Rezervasyonlar yüklenemedi.'
          });
        }
      },
      error: () => {
        this.reservations.set([]);
        this.totalCount.set(0);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Rezervasyonlar yüklenemedi.'
        });
        // ✅ FIX #4: console.error kaldırıldı
      }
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
      // ✅ FIX #6: Math.floor ile float riski kaldırıldı
      this.pageIndex.set(Math.floor(event.first / event.rows) + 1);
    }
    this.loadReservations();
  }

  onSort(event: { field?: string; order?: number }): void {
    if (event.field) {
      this.sortField.set(event.field);
      this.sortOrder.set(event.order ?? -1);
      this.stateService.resetPage();
      this.loadReservations();
    }
  }

  // ==================== DURUM ÇÖZÜMLEME ====================
  // ✅ FIX #8: gereksiz switch kaldırıldı
  resolveStatus(res: Reservation): ReservationStatusKey {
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
  getStatusCount(status: string): number {
    const s = this.stats();
    if (!s) return 0;

    switch (status) {
      case 'PendingPayment': return s.pendingPaymentCount;
      case 'Confirmed': return s.confirmedCount;
      case 'Active': return s.activeCount;
      case 'Completed': return s.completedCount;
      case 'Expired': return s.expiredCount;
      case 'NoShow': return s.noShowCount;
      case 'Cancelled': return s.cancelledCount;
      default: return 0;
    }
  }

  loadStats(): void {
    this.isLoadingStats.set(true);
    // ✅ FIX #2: finalize ile isLoadingStats her durumda false
    this.reservationService.getStats().pipe(
      finalize(() => this.isLoadingStats.set(false))
    ).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.stats.set(res.data);
        }
      },
      error: () => {
        // ✅ FIX #4: console.error kaldırıldı, sessizce geç
      }
    });
  }

  // ==================== NAVİGASYON ====================
  navigateToDetail(reservation: Reservation): void {
    this.router.navigate(['/admin/reservations/detail', reservation.id]);
  }

  // ==================== İPTAL ====================
  canCancel(res: Reservation): boolean {
    const status = this.resolveStatus(res);
    return status === 'PendingPayment' || status === 'Confirmed';
  }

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
            } else {
              // ✅ FIX #11: isSuccessful false ise kullanıcıya bilgi ver
              this.messageService.add({
                severity: 'error',
                summary: 'Hata',
                detail: res.errorMessages?.[0] || 'İptal edilemedi.'
              });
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
}