// core/services/state-services/rental-state.service.ts
import { Injectable, signal } from '@angular/core';
import { RentalFilterParams } from './params/rental-filter-params';


@Injectable({ providedIn: 'root' })
export class RentalStateService {
  readonly filterSearch = signal<string>('');
  readonly selectedStatus = signal<string | null>(null);
  readonly pageIndex = signal<number>(1);
  readonly pageSize = signal<number>(10);
  readonly sortField = signal<string>('createdAt');
  readonly sortOrder = signal<number>(-1);
  readonly activeMode = signal<boolean>(false);

  filterParams(): RentalFilterParams {
    const trimmed = this.filterSearch().trim();
    const field = this.sortField();
    const order = this.sortOrder() === 1 ? 'asc' : 'desc';

    const params: RentalFilterParams = {
      pageNumber: this.pageIndex(),
      pageSize: this.pageSize(),
      searchTerm: trimmed || null,
      status: this.activeMode() ? null : this.selectedStatus(),
      sort: `${field}${order}`
    };

    if (this.activeMode()) {
      params.activeOnly = true;
    }

    return params;
  }

  activateActiveMode(): void {
    this.activeMode.set(true);
    this.resetFilters();
  }

  deactivateActiveMode(): void {
    this.activeMode.set(false);
    this.resetFilters();
  }

  resetPage(): void {
    this.pageIndex.set(1);
  }

  resetFilters(): void {
    this.filterSearch.set('');
    this.selectedStatus.set(null);
    this.sortField.set('createdAt');
    this.sortOrder.set(-1);
    this.pageIndex.set(1);
  }
}