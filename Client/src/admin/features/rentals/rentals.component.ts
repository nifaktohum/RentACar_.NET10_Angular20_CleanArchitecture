import { ChangeDetectionStrategy, Component, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { RentalService } from '../../core/services/rental.service';
import { BreadcrumbService } from '../../core/services/breadcrumb.service';
import { MessageService } from 'primeng/api';
import { Router } from '@angular/router';
import { Rental } from '../../core/models/rental/rental.model';
import { BreadCrumbModel } from '../../core/models/breadcrumb';
import { SortIcon, TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { FormsModule } from '@angular/forms';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';

@Component({
  selector: 'app-rentals',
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
  private rentalService = inject(RentalService);
  private breadcrumbService = inject(BreadcrumbService);
  private messageService = inject(MessageService);
  private router = inject(Router);

  // ==================== STATE ====================
  readonly rentals = signal<Rental[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);

  // Filtreler
  readonly filterSearch = signal<string>('');
  readonly filterStatus = signal<string | null>(null);
  readonly pageIndex = signal<number>(1);
  readonly pageSize = signal<number>(10);
  readonly sortField = signal<string>('createdAt');
  readonly sortOrder = signal<number>(-1);

  // Statü seçenekleri
  readonly statusOptions = [
    { label: 'Tümü', value: null },
    { label: 'Aktif', value: 'Active' },
    { label: 'Tamamlandı', value: 'Completed' },
    { label: 'İptal Edildi', value: 'Cancelled' },
  ];

  // Breadcrumb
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
    this.loadRentals();
  }

  // ==================== LOAD ====================
  loadRentals(): void {
    this.isLoading.set(true);

    const params = {
      pageNumber: this.pageIndex(),
      pageSize: this.pageSize(),
      searchTerm: this.filterSearch() || null,
      status: this.filterStatus(),
      sort: this.getSortParam(),
    };

    this.rentalService.getAll(params).subscribe({
      next: (res) => {
        console.log( res.data?.items);
        
        if (res.isSuccessful && res.data) {
          this.rentals.set(res.data.items || []);
          this.totalCount.set(res.data.totalCount || 0);
        }
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Kiralamalar yüklenemedi.'
        });
        console.error(err);
      },
      complete: () => this.isLoading.set(false)
    });
  }

  private getSortParam(): string {
    // Backend'deki RentalSortingHelper'a göre
    const field = this.sortField();
    const order = this.sortOrder() === 1 ? 'asc' : 'desc';
    return `${field}${order}`;
  }

  // ==================== FILTERS ====================
  onFilterChange(): void {
    this.pageIndex.set(1);
    this.loadRentals();
  }

  onResetFilters(): void {
    this.filterSearch.set('');
    this.filterStatus.set(null);
    this.sortField.set('createdAt');
    this.sortOrder.set(-1);
    this.pageIndex.set(1);
    this.loadRentals();
  }

  // ==================== PAGINATION ====================
  onPageChange(event: TablePageEvent): void {
    const newPageSize = event.rows;

    if (newPageSize !== this.pageSize()) {
      this.pageSize.set(newPageSize);
      this.pageIndex.set(1);
    } else {
      this.pageIndex.set(event.first / event.rows + 1);
    }
    this.loadRentals();
  }

  onSort(event: any): void {
    if (event.field) {
      this.sortField.set(event.field);
      this.sortOrder.set(event.order);
      this.pageIndex.set(1);
      this.loadRentals();
    }
  }


  // ==================== NAVIGATION ====================
  navigateToDetail(rental: Rental): void {
    this.router.navigate(['/admin/rentals/detail', rental.id]);
  }

  navigateToCreate(): void {
    this.router.navigate(['/admin/rentals/create']);
  }

  // ==================== HELPERS ====================
  getStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast' {
    switch (status) {
      case 'Active': return 'info';
      case 'Completed': return 'success';
      case 'Cancelled': return 'danger';
      default: return 'secondary';
    }
  }

  getStatusLabel(status: string): string {
    const labels: Record<string, string> = {
      'Active': 'Aktif',
      'Completed': 'Tamamlandı',
      'Cancelled': 'İptal Edildi',
    };
    return labels[status] || status;
  }

}
