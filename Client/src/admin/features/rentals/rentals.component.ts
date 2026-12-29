// rentals.component.ts
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
  ViewEncapsulation
} from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { finalize } from 'rxjs/operators';
import { TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';

import { RentalService } from '../../core/services/rental.service';
import { RentalStateService } from '../../core/services/state-services/rental-state.service';
import { BreadcrumbService } from '../../core/services/breadcrumb.service';
import { Rental } from '../../core/models/rental/rental.model';
import { BreadCrumbModel } from '../../core/models/breadcrumb';
import { RentalStatsModel } from '../../core/models/rental/rental-stats.model';

type RentalStatusKey = 'Pending' | 'Active' | 'Completed' | 'Cancelled' | 'Overdue';
type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

interface RentalWithInspection extends Rental {
  hasPickupInspection?: boolean;
  pickupInspection?: unknown | null;
  billablePrice?: number | null;
}

@Component({
  selector: 'app-rentals',
  standalone: true,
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
    TooltipModule
  ],
  templateUrl: './rentals.component.html',
  styleUrl: './rentals.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class RentalsComponent implements OnInit {
  private readonly rentalService = inject(RentalService);
  private readonly stateService = inject(RentalStateService);
  private readonly breadcrumbService = inject(BreadcrumbService);
  private readonly messageService = inject(MessageService);
  private readonly router = inject(Router);

  readonly rentals = signal<RentalWithInspection[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);

  readonly stats = signal<RentalStatsModel | null>(null);
  readonly isLoadingStats = signal<boolean>(false);

  readonly filterSearch = this.stateService.filterSearch;
  readonly selectedStatus = this.stateService.selectedStatus;
  readonly pageIndex = this.stateService.pageIndex;
  readonly pageSize = this.stateService.pageSize;
  readonly sortField = this.stateService.sortField;
  readonly sortOrder = this.stateService.sortOrder;

  readonly statusOptions: { label: string; value: string | null }[] = [
    { label: 'Tümü', value: null },
    { label: 'Bekliyor', value: 'Pending' },
    { label: 'Aktif', value: 'Active' },
    { label: 'Gecikmiş İade', value: 'Overdue' },
    { label: 'Tamamlandı', value: 'Completed' },
    { label: 'İptal Edildi', value: 'Cancelled' }
  ];

  private readonly statusLabels: Record<RentalStatusKey, string> = {
    Pending: 'Bekliyor',
    Active: 'Aktif',
    Completed: 'Tamamlandı',
    Cancelled: 'İptal Edildi',
    Overdue: 'Gecikmiş İade'
  };

  private readonly statusSeverities: Record<RentalStatusKey, TagSeverity> = {
    Pending: 'warn',
    Active: 'info',
    Completed: 'success',
    Cancelled: 'danger',
    Overdue: 'danger'
  };

  // ✅ FIX #5: computed ile stats sayıları
  readonly pendingCount = computed(() => this.getStatusCount('Pending'));
  readonly activeCount = computed(() => this.getStatusCount('Active'));
  readonly completedCount = computed(() => this.getStatusCount('Completed'));
  readonly overdueCount = computed(() => this.getStatusCount('Overdue'));
  readonly cancelledCount = computed(() => this.getStatusCount('Cancelled'));

  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    {
      title: 'Anlık Kiralamalar',
      url: '/admin/rentals',
      icon: 'ri-exchange-box-line',
      isActive: true
    }
  ]);

  ngOnInit(): void {
    this.breadcrumbService.reset(this.breadcrumbs());
    this.loadStats();
    this.loadRentals();
  }

  loadRentals(): void {
    this.isLoading.set(true);
    const params = this.stateService.filterParams();

    // ✅ FIX #1: finalize ile isLoading her durumda false
    this.rentalService.getAll(params).pipe(
      finalize(() => this.isLoading.set(false))
    ).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.rentals.set((res.data.items as RentalWithInspection[]) || []);
          this.totalCount.set(res.data.totalCount || 0);
        } else {
          this.rentals.set([]);
          this.totalCount.set(0);
        }
      },
      error: () => {
        this.rentals.set([]);
        this.totalCount.set(0);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Kiralamalar yüklenemedi.'
        });
      }
    });
  }

  // ==================== İSTATİSTİK ====================
  loadStats(): void {
    this.isLoadingStats.set(true);
    // ✅ FIX #2: finalize ile isLoadingStats her durumda false
    this.rentalService.getStats().pipe(
      finalize(() => this.isLoadingStats.set(false))
    ).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.stats.set(res.data);
        }
      },
      error: () => {
        // ✅ FIX #3: console.error kaldırıldı, sessizce geç
      }
    });
  }

  getStatusCount(status: RentalStatusKey | string): number {
    const s = this.stats();
    if (!s) return 0;

    switch (status) {
      case 'Pending': return s.pendingCount ?? 0;
      case 'Active': return s.activeCount ?? 0;
      case 'Overdue': return s.overdueCount ?? 0;
      case 'Completed': return s.completedCount ?? 0;
      case 'Cancelled': return s.cancelledCount ?? 0;
      default: return 0;
    }
  }

  // ==================== FİLTRE / SAYFALAMA / SIRALAMA ====================
  onFilterChange(): void {
    this.stateService.resetPage();
    this.loadRentals();
  }

  onResetFilters(): void {
    this.stateService.resetFilters();
    this.loadRentals();
  }

  onPageChange(event: TablePageEvent): void {
    const newPageSize = event.rows;
    if (newPageSize !== this.pageSize()) {
      this.pageSize.set(newPageSize);
      this.pageIndex.set(1);
    } else {
      this.pageIndex.set(Math.floor(event.first / event.rows) + 1);
    }
    this.loadRentals();
  }

  onSort(event: { field?: string; order?: number }): void {
    if (event.field) {
      this.sortField.set(event.field);
      this.sortOrder.set(event.order ?? -1);
      this.stateService.resetPage();
      this.loadRentals();
    }
  }

  // ==================== DURUM ÇÖZÜMLEME ====================
  private resolveStatus(rental: RentalWithInspection): RentalStatusKey {
    return rental.status as RentalStatusKey;
  }

  getRentalStatusLabel(rental: RentalWithInspection): string {
    const status = this.resolveStatus(rental);
    return this.statusLabels[status] || status;
  }

  getRentalStatusSeverity(rental: RentalWithInspection): TagSeverity {
    const status = this.resolveStatus(rental);
    return this.statusSeverities[status] || 'secondary';
  }

  // ==================== NAVİGASYON ====================
  navigateToDetail(rental: Rental): void {
    this.router.navigate(['/admin/rentals/detail', rental.id]);
  }

  navigateToCreate(): void {
    this.router.navigate(['/admin/rentals/create']);
  }

  getPriceTooltip(rental: RentalWithInspection): string {
    if (!this.hasPriceDifference(rental)) return '';
    const planned = rental.totalPrice;
    const diff = this.getPriceDifference(rental);
    const sign = diff > 0 ? '+' : '';
    return `Planlanan: ${planned.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY' })} | Fark: ${sign}${diff.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY' })}`;
  }


  getDisplayPrice(rental: RentalWithInspection): number {
    return rental.billablePrice ?? rental.totalPrice;
  }

  hasPriceDifference(rental: RentalWithInspection): boolean {
    if (rental.billablePrice == null) return false;
    return Math.abs(rental.billablePrice - rental.totalPrice) > 0.01;
  }

  getPriceDifference(rental: RentalWithInspection): number {
    if (rental.billablePrice == null) return 0;
    return rental.billablePrice - rental.totalPrice;
  }
}