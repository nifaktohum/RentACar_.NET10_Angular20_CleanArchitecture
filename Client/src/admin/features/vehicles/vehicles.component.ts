import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewEncapsulation
} from '@angular/core';
import { CurrencyPipe, NgClass } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, forkJoin } from 'rxjs';
import { MessageService } from 'primeng/api';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TableModule, TablePageEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { InputTextModule } from 'primeng/inputtext';

import { Vehicle } from '../../core/models/vehicle/vehicle.model';
import { VehicleType } from '../../core/models/vehicle/vehicle-type.model';
import { BreadCrumbModel } from '../../core/models/breadcrumb';
import { VehicleService } from '../../core/services/vehicle.service';
import { VehicleTypeService } from '../../core/services/vehicle-type.service';
import { VehicleStateService } from '../../core/services/state-services/vehicle-state.service';
import { PermissionService } from '../../core/services/permission.service';
import { BreadcrumbService } from '../../core/services/breadcrumb.service';
import { CustomConfirmDialogService } from '../../shared/services/custom-confirm-dialog.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-vehicles',
  imports: [
    CardModule,
    ButtonModule,
    FormsModule,
    TableModule,
    TagModule,
    NgClass,
    CurrencyPipe,
    SelectModule,
    TooltipModule,
    InputTextModule
  ],
  templateUrl: './vehicles.component.html',
  styleUrl: './vehicles.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class VehiclesComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  public readonly vehicleService = inject(VehicleService);
  private readonly vehicleTypeService = inject(VehicleTypeService);
  private readonly vehicleStateService = inject(VehicleStateService);
  private readonly permissionService = inject(PermissionService);
  private readonly messageService = inject(MessageService);
  private readonly customConfirmDialogService = inject(CustomConfirmDialogService);
  private readonly breadcrumbService = inject(BreadcrumbService);
  private readonly router = inject(Router);

  // ==================== SIGNALS ====================
  readonly vehicles = signal<Vehicle[]>([]);
  readonly totalCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);
  readonly vehicleTypes = signal<VehicleType[]>([]);

  // Filtreler
  readonly filterSearch = this.vehicleStateService.filterSearch;
  readonly selectedBrand = this.vehicleStateService.selectedBrand;
  readonly selectedModel = this.vehicleStateService.selectedModel;
  readonly selectedType = this.vehicleStateService.selectedType;
  readonly filterIsAvailable = this.vehicleStateService.filterIsAvailable;

  readonly vehicleBrandsDistinct = signal<string[]>([]);
  readonly vehicleModelsDistinct = signal<string[]>([]);
  readonly vehicleTypesDistinct = signal<string[]>([]);

  // Sıralama & Sayfalama
  readonly sortField = this.vehicleStateService.sortField;
  readonly sortOrder = this.vehicleStateService.sortOrder;
  readonly pageIndex = this.vehicleStateService.pageIndex;
  readonly pageSize = this.vehicleStateService.pageSize;

  readonly canCreate = computed(() => this.permissionService.hasPermission('Vehicle.Create'));
  readonly canUpdate = computed(() => this.permissionService.hasPermission('Vehicle.Update'));
  readonly canDelete = computed(() => this.permissionService.hasPermission('Vehicle.Delete'));
  readonly canToggleStatus = computed(() => this.permissionService.hasPermission('Vehicle.Update'));

  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    {
      title: 'Araç Listesi',
      url: '/admin/vehicles',
      icon: 'ri-car-line',
      isActive: true
    }
  ]);

  // ==================== LIFECYCLE ====================
  ngOnInit(): void {
    this.breadcrumbService.reset(this.breadcrumbs());
    this.loadVehicleTypes();
    this.loadVehicles();
    this.loadDistinctFilters();
  }

  // ==================== LOAD METHODS ====================
  private loadDistinctFilters(): void {
    forkJoin({
      brands: this.vehicleService.getBrandsDistinct(),
      models: this.vehicleService.getModelsDistinct(),
      types: this.vehicleService.getTypesDistinct()
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ brands, models, types }) => {
          if (brands.isSuccessful && brands.data) this.vehicleBrandsDistinct.set(brands.data);
          if (models.isSuccessful && models.data) this.vehicleModelsDistinct.set(models.data);
          if (types.isSuccessful && types.data) this.vehicleTypesDistinct.set(types.data);
        }
      });
  }

  loadVehicleTypes(): void {
    this.vehicleTypeService.getAllType()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.vehicleTypes.set(res.data.items ?? []);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: 'Araç tipleri yüklenirken hata oluştu.'
          });
        }
      });
  }

  loadVehicles(): void {
    this.isLoading.set(true);
    const params = this.vehicleStateService.filterParams();

    this.vehicleService.getAll(params)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isLoading.set(false))
      )
      .subscribe({
        next: (response) => {
          if (response.isSuccessful && response.data) {
            this.vehicles.set(response.data.items ?? []);
            this.totalCount.set(response.data.totalCount ?? 0);
          }
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: 'Araç listesi yüklenirken hata oluştu.'
          });
          console.error('API Hatası:', err);
        }
      });
  }

  refreshData(): void {
    this.loadVehicles();
  }

  // ==================== FILTER METHODS ====================
  onFilterChange(): void {
    this.vehicleStateService.resetPage();
    this.loadVehicles();
  }

  onResetFilters(): void {
    this.vehicleStateService.resetFilters();
    this.loadVehicles();
  }

  // ==================== PAGINATION & SORT ====================
  onPageChange(event: TablePageEvent): void {
    const newPageSize = event.rows;
    const oldPageSize = this.pageSize();

    if (newPageSize !== oldPageSize) {
      this.pageSize.set(newPageSize);
      this.pageIndex.set(1);
    } else {
      this.pageIndex.set(Math.floor(event.first / event.rows) + 1);
    }
    this.loadVehicles();
  }

  onSort(event: { field?: string; order?: number }): void {
    if (event.field) {
      this.sortField.set(event.field);
      this.sortOrder.set(event.order ?? 1);
      this.vehicleStateService.resetPage();
      this.loadVehicles();
    }
  }

  // ==================== NAVIGATION ====================
  navigateToAdd(): void {
    this.router.navigate(['/admin/vehicles/create-vehicle']);
  }

  navigateToEdit(vehicle: Vehicle): void {
    this.router.navigate(['/admin/vehicles/edit-vehicle', vehicle.id]);
  }

  navigateToDetail(vehicle: Vehicle): void {
    this.router.navigate(['/admin/vehicles/detail-vehicle', vehicle.id]);
  }

  // ==================== ACTIONS ====================
  deleteVehicle(vehicle: Vehicle): void {
    this.customConfirmDialogService.showDeleteConfirm(
      `${vehicle.brand} ${vehicle.model}`,
      () => {
        this.vehicleService.delete(vehicle.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (response) => {
              if (response.isSuccessful) {
                this.messageService.add({
                  severity: 'success',
                  summary: 'Başarılı',
                  detail: `"${vehicle.brand} ${vehicle.model}" aracı silindi.`,
                  life: 3000
                });
                this.loadVehicles();
                return;
              }
              this.messageService.add({
                severity: 'error',
                summary: 'Hata',
                detail: response.errorMessages?.join(', ') || 'Araç silinemedi.'
              });
            },
            error: (err) => {
              this.messageService.add({
                severity: 'error',
                summary: 'Hata',
                detail: err?.error?.message || 'Araç silinirken hata oluştu.',
                life: 3000
              });
              console.error(err);
            }
          });
      }
    );
  }

  toggleStatus(vehicle: Vehicle): void {
    const newStatus = !vehicle.isActive;

    this.customConfirmDialogService.showStatusChangeConfirm(
      `${vehicle.brand} ${vehicle.model}`,
      newStatus,
      () => {
        this.vehicleService.toggleStatus(vehicle.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (response) => {
              if (response.isSuccessful) {
                this.messageService.add({
                  severity: 'success',
                  summary: 'Başarılı',
                  detail: `"${vehicle.brand} ${vehicle.model}" ${newStatus ? 'aktifleştirildi' : 'pasifleştirildi'}.`,
                  life: 3000
                });
                this.loadVehicles();
              }
            },
            error: (err) => {
              this.messageService.add({
                severity: 'error',
                summary: 'Hata',
                detail: err?.error?.message || 'Durum değiştirilemedi.',
                life: 3000
              });
              console.error(err);
            }
          });
      }
    );
  }

  // ==================== HELPERS ====================
  getStatusSeverity(isActive: boolean): 'success' | 'danger' {
    return isActive ? 'success' : 'danger';
  }

  getStatusLabel(isActive: boolean): string {
    return isActive ? 'Aktif' : 'Pasif';
  }

  getAvailabilitySeverity(isAvailable: boolean): 'success' | 'danger' {
    return isAvailable ? 'success' : 'danger';
  }

  getAvailabilityLabel(isAvailable: boolean): string {
    return isAvailable ? 'Müsait' : 'Kirada';
  }

  getVehicleTypeName(typeId: string): string {
    return this.vehicleTypes().find(t => t.id === typeId)?.name || '-';
  }

  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl) return 'assets/no-image.png';
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) return imageUrl;

    const baseUrl = environment.apiUrl.replace(/\/api\/?$/, '');
    const path = imageUrl.startsWith('/') ? imageUrl : `/${imageUrl}`;
    return `${baseUrl}${path}`;
  }
}