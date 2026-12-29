import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  computed,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
  ViewEncapsulation
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { finalize } from 'rxjs/operators';

import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DividerModule } from 'primeng/divider';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { FileUploadModule, FileUpload, FileUploadHandlerEvent } from 'primeng/fileupload';

import { InspectionService } from '../../core/services/inspection.service';
import { RentalService } from '../../core/services/rental.service';
import { ReservationService } from '../../core/services/reservation.service';
import { VehicleService } from '../../core/services/vehicle.service';
import { DamageModel } from '../../core/models/inspection-form/Damage.model';
import { InspectionPhotoModel } from '../../core/models/inspection-form/InspectionPhoto.model';
import { environment } from '../../../environments/environment';
import { CustomConfirmDialogService } from '../../shared/services/custom-confirm-dialog.service';
import { ExtraService } from '../../core/services/extra.service';
import { SelectModule } from 'primeng/select';
import { ExtraSummaryModel } from '../../core/models/extra/extraSummary.model';
import { SignaturePadComponent } from '../../shared/components/signature-pad/signature-pad.component';

// ✅ FIX #7: headerInfo için tip tanımı
interface HeaderInfo {
  customerName: string;
  vehiclePlate: string;
  vehicleBrand: string;
  vehicleModel: string;
  rentalNumber?: string;
  reservationNumber?: string;
  vehicleId: string;
  totalDays?: number;
  plannedDays?: number;
  vehicleCurrentKilometer?: number;
}

@Component({
  selector: 'app-inspection-form',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CardModule,
    DividerModule,
    InputTextModule,
    InputNumberModule,
    FileUploadModule,
    SelectModule,
    SignaturePadComponent
  ],
  templateUrl: './inspection-form.component.html',
  styleUrl: './inspection-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class InspectionFormComponent implements OnInit, OnDestroy {
  @ViewChild('fileUpload') fileUpload!: FileUpload;

  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private inspectionService = inject(InspectionService);
  private extraService = inject(ExtraService);
  private rentalService = inject(RentalService);
  private reservationService = inject(ReservationService);
  private vehicleService = inject(VehicleService);
  private messageService = inject(MessageService);
  private confirmDialog = inject(CustomConfirmDialogService);
  private cdr = inject(ChangeDetectorRef);

  readonly mode = signal<'pickup' | 'return'>('pickup');
  readonly entityId = signal<string>('');
  readonly entityType = signal<'rental' | 'reservation'>('rental');
  readonly isLoading = signal<boolean>(false);
  readonly isUploading = signal<boolean>(false);
  readonly existingPickupKilometer = signal<number>(0);
  readonly headerInfo = signal<HeaderInfo | null>(null);
  readonly rentalExtras = signal<any[]>([]);
  readonly allExtras = signal<ExtraSummaryModel[]>([]);
  readonly hasExistingInspection = signal<boolean>(false);

  // ✅ FIX #13: ngModel'e bağlı alanlar signal'a çevrildi (OnPush güvenliği)
  readonly kilometer = signal<number | null>(null);
  readonly fuelLevel = signal<number>(100);
  readonly notes = signal<string>('');
  readonly customerApproval = signal<boolean>(false);

  newExtraId = '';
  newExtraQuantity = 1;

  readonly originalTotalPrice = signal<number>(0);
  readonly originalExtrasTotal = signal<number>(0);
  readonly originalProtectionTotal = signal<number>(0);
  readonly originalVehicleTotal = signal<number>(0);

  readonly currentExtrasTotal = computed(() => {
    return this.rentalExtras().reduce((sum, e) => sum + (e.totalPrice || 0), 0);
  });

  readonly priceDifference = computed(() => {
    return this.currentExtrasTotal() - this.originalExtrasTotal();
  });

  readonly currentTotalPrice = computed(() => {
    return this.originalVehicleTotal()
      + this.originalProtectionTotal()
      + this.currentExtrasTotal();
  });

  // ✅ FIX #12: title computed
  readonly title = computed(() =>
    this.mode() === 'pickup' ? 'Araç Teslim Formu' : 'Araç İade Formu'
  );

  // ✅ FIX #13: isKilometerInvalid computed (signal'lara bağlı)
  readonly isKilometerInvalid = computed(() => {
    if (this.mode() === 'pickup') return false;
    const km = this.kilometer();
    return km !== null && km < this.existingPickupKilometer();
  });

  // ✅ FIX #13: referenceKilometer computed
  readonly referenceKilometer = computed(() => {
    if (this.mode() === 'return') return this.existingPickupKilometer();
    return this.headerInfo()?.vehicleCurrentKilometer ?? 0;
  });

  get selectedExtra(): ExtraSummaryModel | undefined {
    return this.allExtras().find(e => e.id === this.newExtraId);
  }

  readonly availableExtras = computed(() => {
    const selectedIds = new Set(
      this.rentalExtras()
        .map(e => String(e?.extraId ?? e?.id ?? '').trim().toLowerCase())
        .filter(Boolean)
    );

    return this.allExtras().filter(
      extra => !selectedIds.has(String(extra.id).trim().toLowerCase())
    );
  });

  damages: DamageModel[] = [];
  photos: InspectionPhotoModel[] = [];
  signatureData: string | null = null;
  private isSubmitted = false;

  newDamage: DamageModel = {
    location: '',
    severity: 'Minor',
    description: '',
    photoUrl: null,
    isPreExisting: false,
    estimatedCost: null
  };

  newPhoto: InspectionPhotoModel = {
    category: 'Front',
    photoUrl: '',
    caption: '',
    sortOrder: 1
  };

  // ✅ FIX #19: debounce'lu draft kaydetme
  private draftTimer: any = null;
  saveDraftDebounced(): void {
    if (this.draftTimer) clearTimeout(this.draftTimer);
    this.draftTimer = setTimeout(() => {
      this.saveDraft();
      this.draftTimer = null;
    }, 400);
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    const mode = this.route.snapshot.paramMap.get('mode') as 'pickup' | 'return';
    const type = this.route.snapshot.queryParamMap.get('type') as 'rental' | 'reservation';

    if (!id || !mode) {
      this.router.navigate(['/admin']);
      return;
    }

    this.entityId.set(id);
    this.mode.set(mode);
    this.entityType.set(type || 'rental');

    // ✅ FIX #14: newDamage.isPreExisting'i mode'a göre başlat
    this.newDamage.isPreExisting = this.mode() === 'pickup';

    this.loadHeaderInfo();
  }

  ngOnDestroy(): void {
    // ✅ FIX #19: bekleyen debounce timer'ı temizle
    if (this.draftTimer) {
      clearTimeout(this.draftTimer);
      this.draftTimer = null;
    }
    if (!this.isSubmitted) {
      this.saveDraft();
    }
  }

  // ==================== DRAFT ====================

  private get draftKey(): string {
    return `inspection_draft_${this.entityType()}_${this.entityId()}_${this.mode()}`;
  }

  saveDraft(): void {
    if (this.hasExistingInspection()) return;

    const draft = {
      kilometer: this.kilometer(),
      fuelLevel: this.fuelLevel(),
      notes: this.notes(),
      damages: this.damages,
      photos: this.photos,
      signatureData: this.signatureData,
      customerApproval: this.customerApproval(),
      rentalExtras: this.rentalExtras()
    };
    sessionStorage.setItem(this.draftKey, JSON.stringify(draft));
  }

  private loadDraft(): void {
    // ✅ FIX #1: gereksiz detectChanges kaldırıldı
    if (this.hasExistingInspection()) {
      return;
    }

    const draft = sessionStorage.getItem(this.draftKey);
    if (!draft) return;

    try {
      const parsed = JSON.parse(draft);

      if (parsed.kilometer !== undefined && parsed.kilometer !== null) {
        this.kilometer.set(parsed.kilometer);
      }
      if (parsed.fuelLevel !== undefined) this.fuelLevel.set(parsed.fuelLevel);
      if (parsed.notes !== undefined) this.notes.set(parsed.notes);
      if (parsed.damages !== undefined) this.damages = parsed.damages;
      if (parsed.photos !== undefined) this.photos = parsed.photos;
      if (parsed.signatureData !== undefined) this.signatureData = parsed.signatureData;
      if (parsed.customerApproval !== undefined) this.customerApproval.set(parsed.customerApproval);
      if (parsed.rentalExtras !== undefined) this.rentalExtras.set(parsed.rentalExtras);

      this.cdr.markForCheck();
    } catch (e) {
      console.error('Taslak yüklenemedi:', e);
      sessionStorage.removeItem(this.draftKey);
    }
  }

  // ==================== HEADER INFO ====================

  private loadHeaderInfo(): void {
    this.isLoading.set(true);
    const id = this.entityId();

    this.extraService.getAll().subscribe({
      next: (extraRes) => {
        if (extraRes.isSuccessful) {
          this.allExtras.set(extraRes.data ?? []);
          this.cdr.markForCheck();
        }
      }
    });

    if (this.entityType() === 'rental') {
      this.rentalService.getById(id).subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.headerInfo.set({
              customerName: res.data.customerFullName,
              vehiclePlate: res.data.vehiclePlate,
              vehicleBrand: res.data.vehicleBrand,
              vehicleModel: res.data.vehicleModel,
              rentalNumber: res.data.rentalNumber,
              vehicleId: res.data.vehicleId,
              totalDays: res.data.totalDays
            });

            this.originalTotalPrice.set(res.data.totalPrice || 0);
            this.originalExtrasTotal.set(res.data.extrasTotalPrice || 0);
            this.originalProtectionTotal.set(res.data.protectionTotalPrice || 0);
            this.originalVehicleTotal.set(res.data.dailyPrice * res.data.totalDays);

            this.rentalExtras.set((res.data.extras || []).map((e: any) => ({
              ...e,
              extraId: e.extraId ?? e.id,
              productName: e.productName ?? e.name,
              unitPrice: e.unitPrice ?? e.price
            })));

            this.kilometer.set(res.data.returnKilometer ?? null);
            this.fuelLevel.set(100);

            const existingInspection = this.mode() === 'pickup'
              ? res.data.pickupInspection
              : res.data.returnInspection;

            if (existingInspection) {
              this.hasExistingInspection.set(true);
              this.kilometer.set(existingInspection.kilometer);
              this.fuelLevel.set(existingInspection.fuelLevel);
              this.notes.set(existingInspection.notes || '');
              this.damages = existingInspection.damages || [];
              this.photos = existingInspection.photos || [];
              this.signatureData = existingInspection.customerSignatureBase64 || null;
            }

            if (this.mode() === 'return' && res.data.pickupInspection) {
              this.existingPickupKilometer.set(res.data.pickupInspection.kilometer);
            }

            // ✅ FIX #4: return modunda pickupInspection yoksa uyarı
            if (this.mode() === 'return' && !res.data.pickupInspection) {
              this.messageService.add({
                severity: 'warn',
                summary: 'Uyarı',
                detail: 'Bu kiralama için teslim (pickup) ekspertizi bulunamadı. Kilometre kontrolü yapılamayacak.'
              });
            }

            this.loadVehicleKilometer(res.data.vehicleId, !!existingInspection);
            this.loadDraft();
            this.cdr.markForCheck();
          }
        },
        complete: () => this.isLoading.set(false)
      });
    } else {
      this.reservationService.getById(id).subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.headerInfo.set({
              customerName: res.data.customerFullName,
              vehiclePlate: res.data.vehiclePlate,
              vehicleBrand: res.data.vehicleBrand,
              vehicleModel: res.data.vehicleModel,
              reservationNumber: res.data.reservationNumber,
              vehicleId: res.data.vehicleId,
              plannedDays: res.data.plannedDays
            });

            this.originalTotalPrice.set(res.data.totalPrice || 0);
            this.originalExtrasTotal.set(res.data.extrasTotalPrice || 0);
            this.originalProtectionTotal.set(res.data.protectionTotalPrice || 0);
            this.originalVehicleTotal.set(res.data.dailyPrice * res.data.plannedDays);

            this.rentalExtras.set((res.data.extras || []).map((e: any) => ({
              ...e,
              extraId: e.extraId ?? e.id,
              productName: e.productName ?? e.name,
              unitPrice: e.unitPrice ?? e.price
            })));

            const existingInspection = this.mode() === 'pickup'
              ? res.data.pickupInspection
              : res.data.returnInspection;

            if (existingInspection) {
              this.hasExistingInspection.set(true);
              this.kilometer.set(existingInspection.kilometer);
              this.fuelLevel.set(existingInspection.fuelLevel);
              this.notes.set(existingInspection.notes || '');
              this.damages = existingInspection.damages || [];
              this.photos = existingInspection.photos || [];
              this.signatureData = existingInspection.customerSignatureBase64 || null;
            }

            if (this.mode() === 'return' && res.data.pickupInspection) {
              this.existingPickupKilometer.set(res.data.pickupInspection.kilometer);
            }

            // ✅ FIX #4
            if (this.mode() === 'return' && !res.data.pickupInspection) {
              this.messageService.add({
                severity: 'warn',
                summary: 'Uyarı',
                detail: 'Bu rezervasyon için teslim (pickup) ekspertizi bulunamadı. Kilometre kontrolü yapılamayacak.'
              });
            }

            this.loadVehicleKilometer(res.data.vehicleId, !!existingInspection);
            this.loadDraft();
            this.cdr.markForCheck();
          }
        },
        complete: () => this.isLoading.set(false)
      });
    }
  }

  private loadVehicleKilometer(vehicleId: string, hasExistingInspection: boolean): void {
    this.vehicleService.getKilometerDistinct(vehicleId).subscribe({
      next: (kmRes) => {
        if (kmRes.isSuccessful) {
          const currentKm = kmRes.data ?? 0;
          this.headerInfo.update(h => h ? { ...h, vehicleCurrentKilometer: currentKm } : h);

          if (this.mode() === 'pickup' && !hasExistingInspection && this.kilometer() === null) {
            this.kilometer.set(currentKm);
          }

          this.cdr.markForCheck();
        }
      }
    });
  }

  // ==================== HASAR ====================

  addDamage(): void {
    if (!this.newDamage.location?.trim()) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Hasar konumu zorunludur!' });
      return;
    }
    // ✅ FIX #5: isPreExisting override kaldırıldı, newDamage'deki değer kullanılıyor
    this.damages.push({
      ...this.newDamage,
      location: this.newDamage.location.trim()
    });
    this.newDamage = {
      location: '',
      severity: 'Minor',
      description: '',
      photoUrl: null,
      isPreExisting: this.mode() === 'pickup',
      estimatedCost: null
    };
    this.saveDraft();
    this.cdr.markForCheck();
  }

  removeDamage(index: number): void {
    this.damages.splice(index, 1);
    this.saveDraft();
    this.cdr.markForCheck();
  }

  getSeverityLabel(severity: string): string {
    switch ((severity || '').toLowerCase()) {
      case 'minor': return 'Küçük';
      case 'major': return 'Büyük';
      case 'critical': return 'Kritik';
      default: return severity || '-';
    }
  }

  // ==================== FOTO ====================

  onCustomPhotoUpload(event: FileUploadHandlerEvent): void {
    const file = event.files[0];
    if (!file) return;

    const info = this.headerInfo();
    if (!info) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Bilgiler yüklenemedi.' });
      return;
    }

    const documentNumber = this.entityType() === 'rental' ? info.rentalNumber : info.reservationNumber;
    const vehicleInfo = `${info.vehicleBrand}-${info.vehicleModel}`.replace(/\s+/g, '-');

    this.isUploading.set(true);

    // ✅ FIX #6: finalize ile isUploading her durumda false olur, fileUpload temizlenir
    this.inspectionService
      .uploadFile(file, documentNumber!, vehicleInfo, this.mode() === 'pickup')
      .pipe(
        finalize(() => {
          this.isUploading.set(false);
          if (this.fileUpload) this.fileUpload.clear();
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.newPhoto.photoUrl = res.data;
            this.addPhoto();
          }
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: err?.error?.errorMessages?.[0] || 'Dosya yüklenemedi.'
          });
        }
      });
  }

  addPhoto(): void {
    if (!this.newPhoto.photoUrl) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Fotoğraf URL zorunludur!' });
      return;
    }
    this.photos.push({ ...this.newPhoto, sortOrder: this.photos.length + 1 });
    this.newPhoto = { category: 'Front', photoUrl: '', caption: '', sortOrder: this.photos.length + 2 };
    this.saveDraft();
    this.cdr.markForCheck();
  }

  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl) return 'assets/no-image.png';
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) return imageUrl;

    const baseUrl = environment.apiUrl.replace(/\/api\/?$/, '');
    const path = imageUrl.startsWith('/') ? imageUrl : `/${imageUrl}`;
    return `${baseUrl}${path}`;
  }

  isVideoFile(url: string | null | undefined): boolean {
    if (!url) return false;
    return /\.(mp4|webm|ogg|mov)$/i.test(url.split('?')[0]);
  }

  removePhoto(photo: InspectionPhotoModel): void {
    this.confirmDialog.showConfirm(
      'Medya Silme',
      'Bu dosyayı silmek istediğinize emin misiniz?',
      () => {
        if (photo.id) {
          this.inspectionService.deletePhoto(photo.id).subscribe({
            next: (res) => {
              if (res.isSuccessful) {
                this.photos = this.photos.filter(p => p !== photo);
                this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'Dosya silindi.' });
                this.saveDraft();
                this.cdr.markForCheck();
              }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Hata', detail: 'Dosya silinemedi.' })
          });
        } else {
          this.inspectionService.deleteTempFile(photo.photoUrl).subscribe({
            next: () => {
              this.photos = this.photos.filter(p => p !== photo);
              this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'Geçici dosya silindi.' });
              this.saveDraft();
              this.cdr.markForCheck();
            },
            error: () => {
              // ✅ FIX #15: temp silme başarısız olsa bile UI'dan kaldır
              this.photos = this.photos.filter(p => p !== photo);
              this.messageService.add({
                severity: 'warn',
                summary: 'Uyarı',
                detail: 'Geçici dosya sunucudan silinemedi ama listeden kaldırıldı.'
              });
              this.saveDraft();
              this.cdr.markForCheck();
            }
          });
        }
      }
    );
  }

  // ==================== İMZA ====================

  onSignatureChange(base64: string | null): void {
    this.signatureData = base64;
    this.saveDraft();
  }

  // ==================== EXTRA ====================

  addExtra(): void {
    if (!this.newExtraId) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Extra seçin!' });
      return;
    }

    const extra = this.availableExtras().find(e => e.id === this.newExtraId);
    if (!extra) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Bu extra zaten eklenmiş!' });
      return;
    }

    const days = this.headerInfo()?.totalDays || this.headerInfo()?.plannedDays || 1;
    const totalPrice = extra.priceType === 'Daily'
      ? extra.price * days * this.newExtraQuantity
      : extra.price * this.newExtraQuantity;

    this.rentalExtras.update(list => [...list, {
      extraId: extra.id,
      productName: extra.name,
      unitPrice: extra.price,
      quantity: this.newExtraQuantity,
      totalPrice: totalPrice,
      priceType: extra.priceType
    }]);

    this.newExtraId = '';
    this.newExtraQuantity = 1;
    this.saveDraft();
    this.cdr.markForCheck();
  }

  removeExtra(extra: any): void {
    this.confirmDialog.showConfirm(
      'Extra Silme',
      `"${extra.productName}" ekstrayı silmek istediğinize emin misiniz?`,
      () => {
        // ✅ FIX #8: tip uyuşmazlığı için String karşılaştırma
        this.rentalExtras.update(list =>
          list.filter(e => String(e.extraId) !== String(extra.extraId))
        );
        this.saveDraft();
        this.cdr.markForCheck();
      }
    );
  }

  // ==================== SUBMIT ====================

  onSubmit(): void {
    if (this.hasExistingInspection()) {
      this.messageService.add({
        severity: 'info',
        summary: 'Bilgi',
        detail: 'Bu ekspertiz zaten kaydedilmiş.'
      });
      return;
    }

    const km = this.kilometer();
    if (km === null || km < 0) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Kilometre zorunludur!' });
      return;
    }

    if (this.isKilometerInvalid()) {
      this.messageService.add({
        severity: 'error', summary: 'Hata',
        detail: 'İade kilometresi, teslim alınan kilometreden küçük olamaz!'
      });
      return;
    }

    if (!this.signatureData) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Uyarı',
        detail: 'Müşteri imzası zorunludur!'
      });
      return;
    }

    if (!this.customerApproval()) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Müşteri onayı zorunludur!' });
      return;
    }

    // ✅ FIX #10: quantity fallback
    const extrasPayload = this.rentalExtras().map(e => ({
      extraId: e.extraId ?? e.id,
      quantity: e.quantity ?? 1
    }));

    const payload: any = {
      rentalId: this.entityType() === 'rental' ? this.entityId() : null,
      reservationId: this.entityType() === 'reservation' ? this.entityId() : null,
      kilometer: km,
      fuelLevel: this.fuelLevel(),
      notes: this.notes() || null,
      customerSignatureBase64: this.signatureData,
      videoUrl: null,
      damages: this.damages,
      photos: this.photos,
      extras: extrasPayload
    };

    this.isLoading.set(true);

    const request$ = this.mode() === 'pickup'
      ? this.inspectionService.createPickup(payload)
      : this.inspectionService.createReturn(payload);

    request$.subscribe({
      next: (res) => {
        if (res.isSuccessful) {
          this.isSubmitted = true;
          this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'İşlem tamamlandı.' });
          sessionStorage.removeItem(this.draftKey);
          this.goBack();
        }
      },
      error: (err) => {
        this.isLoading.set(false);
        this.messageService.add({
          severity: 'error', summary: 'Hata',
          detail: err?.error?.errorMessages?.[0] || 'İşlem başarısız.'
        });
      },
      complete: () => this.isLoading.set(false)
    });
  }

  // ✅ FIX #2: iptal'de draft silme desteği
  goBack(cancelled = false): void {
    if (cancelled) {
      sessionStorage.removeItem(this.draftKey);
    }
    const type = this.entityType();
    const id = this.entityId();
    this.router.navigate([`/admin/${type}s/detail`, id]);
  }
}