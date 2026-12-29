import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, OnDestroy, signal, ViewEncapsulation } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

import { BreadcrumbService } from '../../../core/services/breadcrumb.service';
import { RentalService } from '../../../core/services/rental.service';
import { RentalStateService } from '../../../core/services/state-services/rental-state.service';
import { Rental } from '../../../core/models/rental/rental.model';
import { RentalStatsModel } from '../../../core/models/rental/rental-stats.model';
import { BreadCrumbModel } from '../../../core/models/breadcrumb';

type RentalStatusKey = 'Pending' | 'Active' | 'Completed' | 'Cancelled';
type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

interface RentalWithInspection extends Rental {
  hasPickupInspection?: boolean;
  pickupInspection?: unknown | null;
}

@Component({
  selector: 'app-rentals-active',
  imports: [
    TagModule,
    CurrencyPipe,
    DatePipe,
    TableModule,
    ButtonModule,
    FormsModule,
    CardModule,
    InputTextModule,
    TooltipModule
  ],
  templateUrl: './rentals-active.component.html',
  styleUrl: './rentals-active.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class RentalsActiveComponent implements OnInit, OnDestroy {
  private readonly rentalService = inject(RentalService);
  private readonly stateService = inject(RentalStateService);
  private readonly breadcrumbService = inject(BreadcrumbService);
  private readonly messageService = inject(MessageService);
  private readonly router = inject(Router);

  readonly rentals = signal<RentalWithInspection[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);

  readonly filterSearch = this.stateService.filterSearch;
  readonly pageIndex = this.stateService.pageIndex;
  readonly pageSize = this.stateService.pageSize;
  readonly sortField = this.stateService.sortField;
  readonly sortOrder = this.stateService.sortOrder;

  readonly stats = signal<RentalStatsModel | null>(null);

  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    { title: 'Anlık Kiralamalar', url: '/admin/rentals', icon: 'ri-exchange-box-line', isActive: false },
    { title: 'Kirada Olanlar', url: '/admin/rentals/active', icon: 'ri-car-line', isActive: true }
  ]);

  ngOnInit(): void {
    this.breadcrumbService.reset(this.breadcrumbs());
    this.stateService.activateActiveMode();
    this.loadStats();
    this.loadRentals();
  }

  ngOnDestroy(): void {
    this.stateService.deactivateActiveMode();
  }

  loadRentals(): void {
    this.isLoading.set(true);
    const params = this.stateService.filterParams();

    this.rentalService.getAll(params).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          const items = ((res.data.items as RentalWithInspection[]) || [])
            .filter((r) => this.resolveStatus(r) === 'Active');
          this.rentals.set(items);
          this.totalCount.set(res.data.totalCount || 0);
        } else {
          this.rentals.set([]);
          this.totalCount.set(0);
        }
      },
      error: (err) => {
        this.rentals.set([]);
        this.totalCount.set(0);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Kirada olan kiralamalar yüklenemedi.'
        });
        console.error(err);
      },
      complete: () => this.isLoading.set(false)
    });
  }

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

  private resolveStatus(rental: RentalWithInspection): RentalStatusKey {
    if (rental.status === 'Cancelled' || rental.status === 'Completed') {
      return rental.status as RentalStatusKey;
    }

    const hasPickup =
      rental.hasPickupInspection !== undefined
        ? rental.hasPickupInspection
        : rental.pickupInspection != null;

    if (rental.status === 'Pending' || hasPickup === false) {
      return 'Pending';
    }

    return rental.status as RentalStatusKey;
  }

  getRentalStatusLabel(rental: RentalWithInspection): string {
    const status = this.resolveStatus(rental);
    const labels: Record<RentalStatusKey, string> = {
      Pending: 'Teslim Bekliyor',
      Active: 'Kirada',
      Completed: 'Tamamlandı',
      Cancelled: 'İptal Edildi'
    };
    return labels[status] || status;
  }

  getRentalStatusSeverity(rental: RentalWithInspection): TagSeverity {
    const status = this.resolveStatus(rental);
    const severities: Record<RentalStatusKey, TagSeverity> = {
      Pending: 'warn',
      Active: 'info',
      Completed: 'success',
      Cancelled: 'danger'
    };
    return severities[status] || 'secondary';
  }

  // ==================== İSTATİSTİK ====================
  getStatusCount(key: string): number {
    const s = this.stats();
    if (!s) return 0;

    switch (key) {
      case 'Pending': return s.pendingCount;
      case 'Active': return s.activeCount;
      case 'Completed': return s.completedCount;
      case 'Cancelled': return s.cancelledCount;
      default: return 0;
    }
  }

  loadStats(): void {
    this.rentalService.getStats().subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.stats.set(res.data);
        }
      },
      error: (err) => console.error('Stats yüklenemedi:', err)
    });
  }

  // ==================== NAVİGASYON ====================
  navigateToDetail(rental: Rental): void {
    this.router.navigate(['/admin/rentals/detail', rental.id]);
  }

  // ==================== İADE AL ====================
  openCompleteDialog(rental: Rental): void {
    this.router.navigate(['/admin/inspections', rental.id, 'return'], {
      queryParams: { type: 'rental' }
    });
  }
}