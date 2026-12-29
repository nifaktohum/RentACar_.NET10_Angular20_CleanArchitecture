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
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';

/// --------- SERVİSLER -----------
import { VehicleService } from '../../../core/services/vehicle.service';
import { VehicleModelService } from '../../../core/services/vehicle-model.service';
import { VehicleImageService } from '../../../core/services/vehicle-image.service';
import { BreadcrumbService } from '../../../core/services/breadcrumb.service';
import { CustomConfirmDialogService } from '../../../shared/services/custom-confirm-dialog.service';

/// --------- MODELLER -----------
import { VehicleModel } from '../../../core/models/vehicle/VehicleModel.model';
import { Vehicle } from '../../../core/models/vehicle/vehicle.model';
import { VehicleImage } from '../../../core/models/vehicle/vehicle-image.model';
import { BreadCrumbModel } from '../../../core/models/breadcrumb';
import { CreateVehicleRequest } from '../../../core/models/vehicle/create-vehicle-request';
import { UpdateVehicleRequest } from '../../../core/models/vehicle/UpdateVehicleRequest';

/// --------- YARDIMCILAR / ENV -----------
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { environment } from '../../../../environments/environment';

/// --------- PRIMENG MODÜLLERİ -----------
import { CardModule } from 'primeng/card';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { InputNumber } from 'primeng/inputnumber';
import { Textarea } from 'primeng/textarea';
import { FileUploadModule } from 'primeng/fileupload';
import { ButtonModule } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { showErrorIfNoBackendMessage } from '../../../../core/utils/api-error.util';
import { BranchModel } from '../../../core/models/branch.model';
import { BranchService } from '../../../../core/services/branch.service';

export interface BranchOption {
  id: string;
  name: string;
}

@Component({
  selector: 'app-vehicle-form',
  imports: [
    CardModule,
    FormsModule,
    ReactiveFormsModule,
    SelectModule,
    TagModule,
    InputNumber,
    Textarea,
    FileUploadModule,
    ButtonModule,
    InputText,
    TooltipModule
  ],
  templateUrl: './vehicle-form.component.html',
  styleUrl: './vehicle-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class VehicleFormComponent implements OnInit {

  /// --------- BAĞIMLILIKLAR (INJECT) -----------
  private fb = inject(FormBuilder);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);

  private vehicleService = inject(VehicleService);
  private vehicleModelService = inject(VehicleModelService);
  private vehicleImageService = inject(VehicleImageService);
  private branchService = inject(BranchService);
  private messageService = inject(MessageService);
  private breadcrumbService = inject(BreadcrumbService);
  private customConfirmDialogService = inject(CustomConfirmDialogService);

  /// --------- SIGNALLER: VERİ -----------
  readonly vehicleModels = signal<VehicleModel[]>([]);
  readonly branches = signal<BranchModel[]>([]);
  readonly vehicle = signal<Vehicle | null>(null);
  readonly selectedModel = signal<VehicleModel | null>(null);

  /// --------- SIGNALLER: DURUM -----------
  readonly isEditMode = signal(false);
  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly vehicleId = signal<string | null>(null);

  /// --------- SIGNALLER: RESİM -----------
  readonly mainImageFile = signal<File | null>(null);
  readonly mainImagePreview = signal<string | null>(null);
  readonly additionalFiles = signal<File[]>([]);
  readonly existingImages = signal<VehicleImage[]>([]);
  readonly imagesToDelete = signal<string[]>([]);

  private activeBlobUrls = new Set<string>();

  /// --------- SIGNALLER: DİNAMİK SEÇENEKLER -----------
  readonly colors = signal<string[]>([]);
  readonly fuelTypes = signal<string[]>([]);
  readonly transmissionTypes = signal<string[]>([]);

  /// --------- COMPUTED -----------
  readonly totalImageCount = computed(() =>
    this.existingImages().length +
    (this.mainImageFile() ? 1 : 0) +
    this.additionalFiles().length
  );

  readonly canAddMoreImages = computed(() => this.totalImageCount() < 11);

  readonly vehicleModelDisplay = computed(() => {
    const model = this.selectedModel();
    if (!model) return '';
    return `${model.brand} ${model.name} (${model.vehicleTypeName})`;
  });

  /// --------- FORM -----------
  vehicleForm!: FormGroup;

  /// --------- BREADCRUMB -----------
  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    { title: 'Araç Listesi', url: '/admin/vehicles', icon: 'ri-car-line', isActive: false },
    { title: 'Araç Ekle', url: '/admin/vehicles/create-vehicle', icon: 'ri-add-line', isActive: true }
  ]);

  /// --------- YAŞAM DÖNGÜSÜ -----------
  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.revokeAllBlobUrls());
    this.breadcrumbService.reset(this.breadcrumbs());
    this.loadBranches();
    this.initForm();
    this.loadVehicleModels();
    this.loadDistinctOptions();
    this.checkEditMode();
  }

  /// --------- FORM BAŞLATMA -----------
  private initForm(): void {
    this.vehicleForm = this.fb.group({
      vehicleModelId: ['', [Validators.required]],
      brand: [{ value: '', disabled: true }],
      model: [{ value: '', disabled: true }],
      year: ['', [Validators.required, Validators.pattern(/^\d{4}$/)]],
      plate: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9]{2,8}$/)]],
      color: ['', [Validators.required]],
      branchId: ['', [Validators.required]],
      kilometer: [0, [Validators.required, Validators.min(0)]],
      vinNumber: ['', [Validators.required, Validators.minLength(17), Validators.maxLength(17)]],
      engineNumber: ['', [Validators.required]],

      fuelType: ['', [Validators.required]],
      transmission: ['', [Validators.required]],
      tractionType: ['', [Validators.required]],
      engineVolume: [0, [Validators.required, Validators.min(0.1)]],
      enginePower: [0, [Validators.required, Validators.min(1)]],
      fuelConsumption: [0, [Validators.required, Validators.min(0.1)]],
      seatCount: [4, [Validators.required, Validators.min(1), Validators.max(20)]],
      doorCount: [4, [Validators.required, Validators.min(2), Validators.max(6)]],

      minAge: [18, [Validators.min(18), Validators.max(99)]],
      dailyPrice: [0, [Validators.required, Validators.min(0)]],
      depositAmount: [0, [Validators.min(0)]],
      weeklyDiscountRate: [0, [Validators.min(0), Validators.max(100)]],
      monthlyDiscountRate: [0, [Validators.min(0), Validators.max(100)]],

      lastMaintenanceKm: [0, [Validators.min(0)]],
      nextMaintenanceKm: [0, [Validators.min(0)]],
      lastMaintenanceDate: [null],
      inspectionDate: [null],
      insuranceEndDate: [null],
      cascoEndDate: [null],
      tireStatus: [''],
      generalStatus: [''],

      description: ['']
    });
  }

  private loadBranches(): void {
    this.branchService.getBranches(1, 1000)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            const items = res.data.items ?? [];
            this.branches.set(items.filter(b => b.isActive));
          }
        },
        error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
      });
  }

  /// --------- ALAN NORMALİZASYONU -----------
  protected normalizeUppercaseField(
    controlName: 'plate' | 'vinNumber' | 'engineNumber',
    stripSpaces = false
  ): void {
    const control = this.vehicleForm.get(controlName);
    if (!control) return;

    const current = control.value;
    if (typeof current !== 'string') return;

    const normalized = stripSpaces
      ? current.trim().toUpperCase().replace(/\s+/g, '')
      : current.trim().toUpperCase();

    if (normalized !== current) {
      control.setValue(normalized, { emitEvent: false });
    }
  }

  /// --------- VERİ YÜKLEME -----------
  private loadVehicleModels(): void {
    this.vehicleModelService.getAll({
      pageNumber: 1,
      pageSize: 1000,
      isActive: true
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.vehicleModels.set(res.data.items || []);
            const currentId = this.vehicleForm.getRawValue().vehicleModelId;
            if (currentId) {
              this.onVehicleModelChange(currentId);
            }
          }
        },
        error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
      });
  }

  private loadDistinctOptions(): void {
    this.vehicleService.getColorDistinct()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => { if (res.isSuccessful && res.data) this.colors.set(res.data); } });

    this.vehicleService.getFuelTypeDistinct()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => { if (res.isSuccessful && res.data) this.fuelTypes.set(res.data); } });

    this.vehicleService.getTransmissionDistinct()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => { if (res.isSuccessful && res.data) this.transmissionTypes.set(res.data); } });
  }

  onVehicleModelChange(modelId: string | null): void {
    const model = modelId ? this.vehicleModels().find(m => m.id === modelId) ?? null : null;
    this.selectedModel.set(model);
    this.vehicleForm.patchValue({
      brand: model?.brand ?? '',
      model: model?.name ?? ''
    });
  }

  private checkEditMode(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEditMode.set(true);
      this.vehicleId.set(id);
      this.loadVehicle(id);
      this.updateBreadcrumb('Düzenle');
    }
  }

  private loadVehicle(id: string): void {
    this.isLoading.set(true);
    this.vehicleService.getById(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isLoading.set(false))
      )
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.vehicle.set(res.data);
            this.patchForm(res.data);
            this.loadExistingImages(id);
          }
        },
        error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
      });
  }

  private patchForm(vehicle: Vehicle): void {
    const vWithKm = vehicle as Vehicle & { kilometer?: number };
    this.vehicleForm.patchValue({
      vehicleModelId: vehicle.vehicleModelId,
      brand: vehicle.brand || '',
      model: vehicle.model || '',
      year: vehicle.year,
      plate: vehicle.plate,
      color: vehicle.color,
      branchId: vehicle.branchId,
      kilometer: vWithKm.kilometer ?? vehicle.lastMaintenanceKm ?? 0,
      vinNumber: vehicle.vinNumber,
      engineNumber: vehicle.engineNumber,
      fuelType: vehicle.fuelType,
      transmission: vehicle.transmission,
      tractionType: vehicle.tractionType,
      engineVolume: vehicle.engineVolume,
      enginePower: vehicle.enginePower,
      fuelConsumption: vehicle.fuelConsumption,
      seatCount: vehicle.seatCount,
      doorCount: vehicle.doorCount,
      minAge: vehicle.minAge,
      dailyPrice: vehicle.dailyPrice,
      depositAmount: vehicle.depositAmount,
      weeklyDiscountRate: vehicle.weeklyDiscountRate,
      monthlyDiscountRate: vehicle.monthlyDiscountRate,
      lastMaintenanceKm: vehicle.lastMaintenanceKm,
      nextMaintenanceKm: vehicle.nextMaintenanceKm,
      lastMaintenanceDate: vehicle.lastMaintenanceDate ? new Date(vehicle.lastMaintenanceDate) : null,
      inspectionDate: vehicle.inspectionDate ? new Date(vehicle.inspectionDate) : null,
      insuranceEndDate: vehicle.insuranceEndDate ? new Date(vehicle.insuranceEndDate) : null,
      cascoEndDate: vehicle.cascoEndDate ? new Date(vehicle.cascoEndDate) : null,
      tireStatus: vehicle.tireStatus,
      generalStatus: vehicle.generalStatus,
      description: vehicle.description
    });
    this.onVehicleModelChange(vehicle.vehicleModelId);
  }

  private loadExistingImages(vehicleId: string): void {
    this.vehicleImageService.getImagesByVehicle(vehicleId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.existingImages.set(res.data);
            const mainImage = res.data.find(img => img.isMain);
            if (mainImage) {
              this.mainImagePreview.set(this.getImageUrl(mainImage.imageUrl));
            }
          }
        }
      });
  }

  private updateBreadcrumb(title: string): void {
    const updated = this.breadcrumbs().map((item, idx, arr) =>
      idx === arr.length - 1 ? { ...item, title: `Araç ${title}` } : item
    );
    this.breadcrumbs.set(updated);
    this.breadcrumbService.update(updated);
  }

  /// --------- RESİM İŞLEMLERİ -----------
  onMainImageSelected(event: any): void {
    const files = event.files;
    if (!files || files.length === 0) return;

    const file = files[0] as File;
    if (file.size > 5 * 1024 * 1024) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: "Resim 5MB'dan büyük olamaz." });
      return;
    }

    this.mainImageFile.set(file);
    this.mainImagePreview.set(this.createTrackedBlobUrl(file));
  }

  removeMainImage(): void {
    this.mainImageFile.set(null);
    const existingMain = this.existingImages().find(img => img.isMain);
    this.mainImagePreview.set(existingMain ? this.getImageUrl(existingMain.imageUrl) : null);
  }

  onAdditionalImagesSelected(event: any): void {
    const files = event.files;
    if (!files || files.length === 0) return;

    const fileList = Array.from(files) as File[];
    if (this.totalImageCount() + fileList.length > 11) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'En fazla 11 resim yükleyebilirsiniz.' });
      return;
    }

    this.additionalFiles.update(current => [...current, ...fileList]);
  }

  removeAdditionalFile(index: number): void {
    this.additionalFiles.update(files => files.filter((_, i) => i !== index));
  }

  removeExistingImage(image: VehicleImage, event: Event): void {
    event.stopPropagation();

    if (image.isMain) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Uyarı',
        detail: 'Vitrin resmini silemezsiniz. Önce başka bir resmi vitrin yapın.'
      });
      return;
    }

    this.customConfirmDialogService.showDeleteConfirm(
      'Bu resmi silmek istediğinize emin misiniz?',
      () => {
        this.imagesToDelete.update(ids => [...ids, image.id]);
        this.existingImages.update(images => images.filter(img => img.id !== image.id));
        this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'Resim silinecekler listesine eklendi.' });
      }
    );
  }

  onImageClick(image: VehicleImage): void {
    if (image.isMain) return;

    const vehicleId = this.vehicleId();
    if (!vehicleId) {
      this.messageService.add({ severity: 'error', summary: 'Hata', detail: 'Araç ID bulunamadı.' });
      return;
    }

    this.customConfirmDialogService.showConfirm(
      'Vitrin Resmini Değiştir',
      'Bu resmi vitrin resmi yapmak istediğinize emin misiniz?',
      () => {
        this.vehicleImageService.setMainImage(vehicleId, image.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (response) => {
              if (response.isSuccessful) {
                this.existingImages.update(images =>
                  images.map(img => ({ ...img, isMain: img.id === image.id }))
                );
                this.mainImagePreview.set(this.getImageUrl(image.imageUrl));
                this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'Vitrin resmi güncellendi.' });
              }
            },
            error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
          });
      }
    );
  }

  /// --------- KAYIT -----------
  async onSubmit(): Promise<void> {
    this.normalizeUppercaseField('plate', true);
    this.normalizeUppercaseField('vinNumber');
    this.normalizeUppercaseField('engineNumber');

    if (this.vehicleForm.invalid) {
      this.markAllFieldsAsTouched();
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Lütfen tüm zorunlu alanları doldurun.' });
      return;
    }

    this.isSubmitting.set(true);

    if (this.isEditMode()) {
      this.updateVehicle();
    } else {
      this.createVehicle();
    }
  }

  private createVehicle(): void {
    const raw = this.vehicleForm.getRawValue();
    const request: CreateVehicleRequest & { branchId?: string; vinNumber?: string; engineNumber?: string; kilometer?: number } = {
      vehicleModelId: raw.vehicleModelId,
      brand: raw.brand,
      model: raw.model,
      year: raw.year,
      plate: raw.plate,
      color: raw.color,
      branchId: raw.branchId,
      kilometer: raw.kilometer,
      vinNumber: raw.vinNumber,
      engineNumber: raw.engineNumber,
      fuelType: raw.fuelType,
      transmission: raw.transmission,
      seatCount: raw.seatCount,
      doorCount: raw.doorCount,
      minAge: raw.minAge || null,
      dailyPrice: raw.dailyPrice,
      description: raw.description || null,
      imageFile: this.mainImageFile()
    };

    this.vehicleService.create(request as CreateVehicleRequest)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmitting.set(false))
      )
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            const newVehicleId = res.data.id;
            if (this.additionalFiles().length > 0) {
              this.uploadAdditionalImages(newVehicleId);
            } else {
              this.onSuccess('Araç başarıyla oluşturuldu.');
            }
          }
        },
        error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
      });
  }

  private updateVehicle(): void {
    const id = this.vehicleId();
    const v = this.vehicle();
    if (!id || !v) return;

    const raw = this.vehicleForm.getRawValue();
    const request: UpdateVehicleRequest & { kilometer?: number } = {
      id,
      brand: raw.brand,
      model: raw.model,
      year: raw.year,
      plate: raw.plate,
      color: raw.color,
      vehicleModelId: raw.vehicleModelId,
      fuelType: raw.fuelType,
      transmission: raw.transmission,
      seatCount: raw.seatCount,
      doorCount: raw.doorCount,
      minAge: raw.minAge || null,
      dailyPrice: raw.dailyPrice,
      description: raw.description || null,

      branchId: raw.branchId || v.branchId,
      vinNumber: raw.vinNumber || v.vinNumber,
      engineNumber: raw.engineNumber || v.engineNumber,
      kilometer: raw.kilometer,
      tractionType: v.tractionType,
      engineVolume: v.engineVolume,
      enginePower: v.enginePower,
      fuelConsumption: v.fuelConsumption,
      depositAmount: v.depositAmount,
      weeklyDiscountRate: v.weeklyDiscountRate,
      monthlyDiscountRate: v.monthlyDiscountRate,
      lastMaintenanceKm: v.lastMaintenanceKm,
      nextMaintenanceKm: v.nextMaintenanceKm,
      lastMaintenanceDate: v.lastMaintenanceDate,
      inspectionDate: v.inspectionDate,
      insuranceEndDate: v.insuranceEndDate,
      cascoEndDate: v.cascoEndDate,
      tireStatus: v.tireStatus,
      generalStatus: v.generalStatus,
      isActive: v.isActive
    };

    this.vehicleService.update(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmitting.set(false))
      )
      .subscribe({
        next: (res) => {
          if (res.isSuccessful) {
            if (this.additionalFiles().length > 0) {
              this.uploadAdditionalImages(id);
            } else {
              this.handlePostUpdate(id);
            }
          }
        },
        error: (err) => showErrorIfNoBackendMessage(this.messageService, err)
      });
  }

  private uploadAdditionalImages(vehicleId: string): void {
    const files = this.additionalFiles();
    if (files.length === 0) {
      this.handlePostUpdate(vehicleId);
      return;
    }

    this.vehicleImageService.uploadImages(vehicleId, files, false)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.handlePostUpdate(vehicleId),
        error: () => {
          this.messageService.add({
            severity: 'warn',
            summary: 'Uyarı',
            detail: 'Araç kaydedildi ancak ek resimler yüklenemedi.'
          });
          this.handlePostUpdate(vehicleId);
        }
      });
  }

  private handlePostUpdate(vehicleId: string): void {
    const toDelete = this.imagesToDelete();
    if (toDelete.length > 0) {
      this.deleteImages(toDelete, () => {
        this.onSuccess(this.isEditMode() ? 'Araç güncellendi.' : 'Araç oluşturuldu.');
      });
    } else {
      this.onSuccess(this.isEditMode() ? 'Araç güncellendi.' : 'Araç oluşturuldu.');
    }
  }

  private deleteImages(imageIds: string[], onComplete: () => void): void {
    let completed = 0;
    const total = imageIds.length;

    imageIds.forEach(id => {
      this.vehicleImageService.deleteImage(id)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => { if (++completed === total) onComplete(); },
          error: () => { if (++completed === total) onComplete(); }
        });
    });
  }

  private onSuccess(message: string): void {
    this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: message });
    this.router.navigate(['/admin/vehicles']);
  }

  private markAllFieldsAsTouched(): void {
    Object.values(this.vehicleForm.controls).forEach(control => control.markAsTouched());
  }

  isFieldInvalid(fieldName: string): boolean {
    const control = this.vehicleForm.get(fieldName);
    return !!(control && control.invalid && (control.dirty || control.touched));
  }

  getFieldError(fieldName: string): string {
    const control = this.vehicleForm.get(fieldName);
    if (!control) return '';

    if (control.hasError('required')) return 'Bu alan zorunludur.';
    if (control.hasError('pattern')) {
      if (fieldName === 'year') return 'Geçerli bir yıl giriniz (örn: 2024).';
      if (fieldName === 'plate') return 'Geçerli bir plaka giriniz (örn: 34ABC123).';
    }
    if (control.hasError('minlength') && fieldName === 'vinNumber') return 'Şasi numarası 17 karakter olmalıdır.';
    if (control.hasError('maxlength') && fieldName === 'vinNumber') return 'Şasi numarası 17 karakter olmalıdır.';
    if (control.hasError('min')) {
      if (fieldName === 'kilometer') return 'Kilometre 0 veya daha büyük olmalıdır.';
      if (fieldName === 'dailyPrice') return "Fiyat 0'dan büyük olmalıdır.";
      if (fieldName === 'engineVolume') return "Motor hacmi 0'dan büyük olmalıdır.";
      if (fieldName === 'enginePower') return "Motor gücü 0'dan büyük olmalıdır.";
      if (fieldName === 'fuelConsumption') return "Yakıt tüketimi 0'dan büyük olmalıdır.";
    }
    if (control.hasError('max') && (fieldName === 'weeklyDiscountRate' || fieldName === 'monthlyDiscountRate')) {
      return 'İndirim oranı 0-100 arasında olmalıdır.';
    }
    return 'Geçersiz değer.';
  }

  getImageUrl(imageUrl: string | null | undefined): string | null {
    if (!imageUrl || imageUrl.trim() === '') return null;
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) return imageUrl;

    const baseUrl = environment.apiUrl.replace(/\/api\/?$/, '');
    const path = imageUrl.startsWith('/') ? imageUrl : `/${imageUrl}`;
    return `${baseUrl}${path}`;
  }

  getFileUrl(file: File): string {
    return this.createTrackedBlobUrl(file);
  }

  private createTrackedBlobUrl(file: File): string {
    const url = URL.createObjectURL(file);
    this.activeBlobUrls.add(url);
    return url;
  }

  private revokeAllBlobUrls(): void {
    this.activeBlobUrls.forEach(url => URL.revokeObjectURL(url));
    this.activeBlobUrls.clear();
  }

  goBack(): void {
    const hasChanges = this.mainImageFile() ||
      this.additionalFiles().length > 0 ||
      this.vehicleForm.dirty ||
      this.imagesToDelete().length > 0;

    if (hasChanges) {
      this.customConfirmDialogService.showConfirm(
        'Değişiklikler Kaydedilmedi',
        'Bu sayfadan ayrılmak istediğinize emin misiniz?',
        () => this.router.navigate(['/admin/vehicles'])
      );
    } else {
      this.router.navigate(['/admin/vehicles']);
    }
  }
}