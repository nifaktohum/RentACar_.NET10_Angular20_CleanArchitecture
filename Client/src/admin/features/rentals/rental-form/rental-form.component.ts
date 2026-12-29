import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { BranchService } from '../../../../core/services/branch.service';
import { BreadcrumbService } from '../../../core/services/breadcrumb.service';
import { CustomerManagementService } from '../../../core/services/customers/customer-management.service';
import { ExtraService } from '../../../core/services/extra.service';
import { RentalService } from '../../../core/services/rental.service';
import { VehicleService } from '../../../core/services/vehicle.service';
import { CustomerListDto } from '../../../core/models/customers/customer.model';
import { BranchModel } from '../../../core/models/branch.model';
import { Vehicle } from '../../../core/models/vehicle/vehicle.model';
import { SelectedExtra } from '../../../core/models/rental-extra/selected-extra.model';
import { BreadCrumbModel } from '../../../core/models/breadcrumb';
import { environment } from '../../../../environments/environment';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { FileUploadModule } from 'primeng/fileupload';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { Textarea } from 'primeng/textarea';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { StepPanel, StepperModule } from 'primeng/stepper';
import { Message } from 'primeng/message';
import { DatePickerModule } from 'primeng/datepicker';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { ProtectionPackageService } from '../../../core/services/protection-packages/protection-package.service';
import {
  DeductibleType,
  ProtectionLevel,
  ProtectionPackage
} from '../../../core/models/protection-package/protection-package.model';
import { ExtraSummaryModel } from '../../../core/models/extra/extraSummary.model';

@Component({
  selector: 'app-rental-form',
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
    TooltipModule,
    DividerModule,
    CurrencyPipe,
    DatePipe,
    StepPanel,
    Message,
    DatePickerModule,
    AutoCompleteModule,
    StepperModule
  ],
  templateUrl: './rental-form.component.html',
  styleUrl: './rental-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RentalFormComponent implements OnInit {
  // ==================== SERVİSLER ====================
  private readonly breadcrumbService = inject(BreadcrumbService);
  private readonly customerService = inject(CustomerManagementService);
  private readonly messageService = inject(MessageService);
  private readonly branchService = inject(BranchService);
  private readonly vehicleService = inject(VehicleService);
  private readonly extraService = inject(ExtraService);
  private readonly rentalService = inject(RentalService);
  private readonly router = inject(Router);
  private readonly protectionService = inject(ProtectionPackageService);

  // ==================== SABİTLER ====================
  /** Taslak ve aktif adımın localStorage anahtarları. */
  private readonly storageKeys = {
    step: 'rental_current_step',
    draft: 'rental_draft',
  } as const;

  /** Bugünün başlangıcı (saat 00:00) — datepicker minDate için. */
  readonly today = new Date(new Date().setHours(0, 0, 0, 0));

  /** İade tarihi için minimum tarih — başlangıç tarihi seçiliyse o, değilse bugün. */
  readonly minReturnDate = computed(() => this.startDate() ?? this.today);

  /** Sihirbazın aktif adımı (1..6). */
  readonly currentStep = signal<number>(this.getInitialStep());

  // ==================== STEP 1: MÜŞTERİ ====================
  /** Autocomplete önerileri. */
  readonly customerSuggestions = signal<CustomerListDto[]>([]);
  /** Seçilen müşteri. */
  readonly selectedCustomer = signal<CustomerListDto | null>(null);
  /** Müşteri araması devam ediyor mu? */
  readonly isSearchingCustomer = signal<boolean>(false);

  // ==================== STEP 2: TARİH + ŞUBE ====================
  /** Aktif şubeler. */
  readonly branches = signal<BranchModel[]>([]);
  /** Alış şubesi. */
  readonly selectedPickupBranch = signal<BranchModel | null>(null);
  /** İade şubesi (opsiyonel — boşsa alış şubesi kullanılır). */
  readonly selectedReturnBranch = signal<BranchModel | null>(null);
  /** Kiralama başlangıç tarihi. */
  readonly startDate = signal<Date | null>(null);
  /** Kiralama bitiş tarihi. */
  readonly endDate = signal<Date | null>(null);

  // ==================== STEP 3: ARAÇ ====================
  /** Seçilen tarih aralığında müsait araçlar. */
  readonly availableVehicles = signal<Vehicle[]>([]);
  /** Seçilen araç. */
  readonly selectedVehicle = signal<Vehicle | null>(null);
  /** Araçlar yükleniyor mu? */
  readonly isLoadingVehicles = signal<boolean>(false);

  // ==================== STEP 4: KORUMA PAKETİ ====================
  /** Aktif koruma paketleri. */
  readonly allProtectionPackages = signal<ProtectionPackage[]>([]);
  /** Seçilen koruma paketi (opsiyonel). */
  readonly selectedProtectionPackage = signal<ProtectionPackage | null>(null);
  /** Koruma paketleri yükleniyor mu? */
  readonly isLoadingProtection = signal<boolean>(false);

  // ==================== STEP 5: EXTRALAR ====================
  /** Aktif ekstra ürünleri. */
  readonly allExtras = signal<ExtraSummaryModel[]>([]);
  /** Seçilen ekstralar (extra + quantity). */
  readonly selectedExtras = signal<SelectedExtra[]>([]);
  /** Ekstralar yükleniyor mu? */
  readonly isLoadingExtras = signal<boolean>(false);

  // ==================== STEP 6: ÖZET ====================
  /** Kiralama notu. */
  readonly notes = signal<string>('');
  /** Otomatik üretilen ödeme referansı (manuel kiralama). */
  readonly paymentIdInput = signal<string>(`MANUAL-${Date.now()}`);
  /** Submit devam ediyor mu? */
  readonly isSubmitting = signal<boolean>(false);

  // ==================== HESAPLAMALAR ====================
  /** Kiralama gün sayısı — en az 1. */
  readonly plannedDays = computed(() => {
    const s = this.startDate();
    const e = this.endDate();
    if (!s || !e) return 0;

    const startUtc = Date.UTC(s.getFullYear(), s.getMonth(), s.getDate());
    const endUtc = Date.UTC(e.getFullYear(), e.getMonth(), e.getDate());

    if (endUtc < startUtc) return 0;
    const diffDays = Math.round((endUtc - startUtc) / (1000 * 60 * 60 * 24));
    return Math.max(diffDays, 1);
  });

  /** Araç kiralama bedeli (günlük fiyat × gün). */
  readonly vehicleTotal = computed(() => {
    const v = this.selectedVehicle();
    const d = this.plannedDays();
    if (!v || d === 0) return 0;
    return v.dailyPrice * d;
  });

  /** Seçili koruma paketinin aktif günlük fiyatı. */
  readonly protectionDailyPrice = computed(() => {
    const p = this.selectedProtectionPackage();
    if (!p || !p.pricing || p.pricing.length === 0) return 0;
    const valid = p.pricing.find(pr => pr.isDefault && pr.isCurrentlyValid);
    return valid?.dailyPrice ?? 0;
  });

  /** Koruma paketi toplam bedeli (günlük × gün). */
  readonly protectionTotalPrice = computed(() => {
    const d = this.plannedDays();
    return Math.round(this.protectionDailyPrice() * d * 100) / 100;
  });

  /** Ekstraların toplam bedeli (günlük/single fiyat × adet). */
  readonly extrasTotal = computed(() => {
    const d = this.plannedDays();
    return this.selectedExtras().reduce((sum, se) => {
      const unit = se.extra.priceType === 'Daily' ? se.extra.price * d : se.extra.price;
      return sum + unit * se.quantity;
    }, 0);
  });

  /** Genel toplam: araç + ekstra + koruma. */
  readonly grandTotal = computed(() =>
    this.vehicleTotal() + this.extrasTotal() + this.protectionTotalPrice()
  );

  // ==================== ADIM VALİDASYONLARI ====================
  /** Step 1 geçerli mi? (müşteri seçili) */
  readonly isStep1Valid = computed(() => this.selectedCustomer() !== null);

  /** Step 2 geçerli mi? (tarih + şube + bitiş > başlangıç) */
  readonly isStep2Valid = computed(() => {
    const s = this.startDate();
    const e = this.endDate();
    if (!s || !e || !this.selectedPickupBranch()) return false;
    return e.getTime() > s.getTime();
  });

  /** Step 3 geçerli mi? (araç seçili) */
  readonly isStep3Valid = computed(() => this.selectedVehicle() !== null);

  /** Step 4 geçerli mi? (koruma opsiyonel) */
  readonly isStep4Valid = computed(() => true);

  /** Step 5 geçerli mi? (ekstra opsiyonel) */
  readonly isStep5Valid = computed(() => true);

  /** Tüm adımlar geçerli mi? (submit butonu için) */
  readonly isAllValid = computed(() =>
    this.isStep1Valid() && this.isStep2Valid() && this.isStep3Valid() &&
    this.isStep4Valid() && this.isStep5Valid());

  // ==================== BREADCRUMB ====================
  readonly breadcrumbs = signal<BreadCrumbModel[]>([
    { title: 'Anlık Kiralamalar', url: '/admin/rentals', icon: 'ri-exchange-box-line', isActive: false },
    { title: 'Yeni Kiralama', url: '/admin/rentals/create', icon: 'ri-add-line', isActive: true },
  ]);

  // ==================== LIFECYCLE ====================
  /** Sayfa açılırken şube, ekstra ve koruma paketlerini paralel yükle, sonra taslağı geri yükle. */
  async ngOnInit(): Promise<void> {
    this.breadcrumbService.reset(this.breadcrumbs());

    await Promise.all([
      this.loadBranchesAsync(),
      this.loadExtrasAsync(),
      this.loadProtectionPackagesAsync(),
    ]);

    this.loadDraft();
  }

  // ==================== VERİ YÜKLEME ====================

  /** Koruma paketlerini async yükler (Promise döner, ngOnInit'te await edilir). */
  private loadProtectionPackagesAsync(): Promise<void> {
    return new Promise((resolve) => {
      this.isLoadingProtection.set(true);
      this.protectionService.getAll().subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            const active = res.data
              .filter(p => p.isActive)
              .sort((a, b) => a.displayOrder - b.displayOrder);
            this.allProtectionPackages.set(active);
          }
        },
        complete: () => { this.isLoadingProtection.set(false); resolve(); },
        error: () => { this.isLoadingProtection.set(false); resolve(); }
      });
    });
  }

  /** localStorage'dan taslağı geri yükler. */
  private loadDraft(): void {
    const draft = localStorage.getItem(this.storageKeys.draft);
    if (!draft) return;

    try {
      const parsed = JSON.parse(draft);

      // 1. Müşteri
      if (parsed.customer) {
        this.selectedCustomer.set(parsed.customer);
      }

      // 2. Şubeler (ID üzerinden bul)
      if (parsed.pickupBranchId) {
        const foundPickup = this.branches().find(b => b.id === parsed.pickupBranchId);
        if (foundPickup) this.selectedPickupBranch.set(foundPickup);
      }
      if (parsed.returnBranchId) {
        const foundReturn = this.branches().find(b => b.id === parsed.returnBranchId);
        if (foundReturn) this.selectedReturnBranch.set(foundReturn);
      }

      // 3. Tarihler
      if (parsed.startDate) {
        const sd = new Date(parsed.startDate);
        if (!isNaN(sd.getTime())) this.startDate.set(sd);
      }
      if (parsed.endDate) {
        const ed = new Date(parsed.endDate);
        if (!isNaN(ed.getTime())) this.endDate.set(ed);
      }

      // 4. Araç + koruma
      if (parsed.vehicle) {
        this.selectedVehicle.set(parsed.vehicle);
      }
      if (parsed.protectionPackage) {
        this.selectedProtectionPackage.set(parsed.protectionPackage);
      }

      // 5. Extralar (ID üzerinden bul, totalPrice'ı yeniden hesapla)
      if (parsed.extras && parsed.extras.length > 0) {
        const restoredExtras: SelectedExtra[] = parsed.extras
          .map((se: any) => {
            const foundExtra = this.allExtras().find(e => e.id === se.extraId);
            if (!foundExtra) return null;

            return {
              extra: foundExtra,
              quantity: se.quantity,
              totalPrice: this.calculateExtraTotal(foundExtra, se.quantity)
            } as SelectedExtra;
          })
          .filter((se: any): se is SelectedExtra => se !== null);

        this.selectedExtras.set(restoredExtras);
      }

      // 6. Notlar
      if (parsed.notes) {
        this.notes.set(parsed.notes);
      }

      // 7. 3. adımdaysak ve tarih/şube seçiliyse araçları yükle
      if (this.currentStep() === 3 && this.isStep2Valid()) {
        setTimeout(() => this.loadAvailableVehicles(), 500);
      }

    } catch (e) {
      console.error('Taslak yüklenemedi:', e);
      localStorage.removeItem(this.storageKeys.draft);
    }
  }

  /** Mevcut state'i localStorage'a taslak olarak yazar. */
  saveDraft(): void {
    const draftData = {
      customer: this.selectedCustomer(),
      pickupBranchId: this.selectedPickupBranch()?.id ?? null,
      returnBranchId: this.selectedReturnBranch()?.id ?? null,
      startDate: this.startDate()?.toISOString(),
      endDate: this.endDate()?.toISOString(),
      vehicle: this.selectedVehicle(),
      protectionPackage: this.selectedProtectionPackage(),
      extras: this.selectedExtras().map((se) => ({
        extraId: se.extra.id,
        quantity: se.quantity,
      })),
      notes: this.notes(),
    };

    localStorage.setItem(this.storageKeys.draft, JSON.stringify(draftData));
  }

  /** localStorage'dan başlangıç adımını okur (1..6 arası). */
  private getInitialStep(): number {
    const saved = Number(localStorage.getItem(this.storageKeys.step));
    return Number.isInteger(saved) && saved >= 1 && saved <= 6 ? saved : 1;
  }

  /** Adım değiştiğinde state'i günceller, taslağı kaydeder, gerekirse araçları yükler. */
  onStepChange(step: number | undefined): void {
    if (step === undefined || step === null) return;

    const validStep = Math.min(Math.max(step, 1), 6);
    this.currentStep.set(validStep);
    localStorage.setItem(this.storageKeys.step, validStep.toString());
    this.saveDraft();

    if (validStep === 3 && this.availableVehicles().length === 0 && this.isStep2Valid()) {
      this.loadAvailableVehicles();
    }
  }

  // ==================== STEP 1: MÜŞTERİ ====================
  /** Autocomplete için müşteri arar. */
  searchCustomer(event: { query: string }): void {
    const term = event.query?.trim() ?? '';
    this.isSearchingCustomer.set(true);

    this.customerService.searchCustomers(term, 10).subscribe({
      next: (res) => {
        if (res.isSuccessful && res.data) {
          this.customerSuggestions.set(res.data.items);
        }
      },
      complete: () => this.isSearchingCustomer.set(false),
      error: () => {
        this.isSearchingCustomer.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'Müşteri araması başarısız.',
        });
      },
    });
  }

  /** Müşteri seçildiğinde aracı ve müsait araç listesini sıfırlar. */
  onCustomerSelected(customer: CustomerListDto): void {
    this.selectedCustomer.set(customer);
    this.selectedVehicle.set(null);
    this.availableVehicles.set([]);
    this.saveDraft();
  }

  /** Müşterinin görüntülenecek adını döner (kurumsalda companyName). */
  getCustomerDisplayName(c: CustomerListDto | null): string {
    if (!c) return '-';
    if (c.type === 'Corporate') return c.companyName?.trim() || '-';
    return `${c.firstName ?? ''} ${c.lastName ?? ''}`.trim() || '-';
  }

  // ==================== STEP 2: ŞUBE + TARİH ====================
  /** Aktif şubeleri async yükler. */
  private loadBranchesAsync(): Promise<void> {
    return new Promise((resolve) => {
      this.branchService.getBranches(1, 100).subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.branches.set(res.data.items.filter((b) => b.isActive));
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: 'Şubeler yüklenemedi.',
          });
        },
        complete: () => resolve(),
      });
    });
  }

  /** Tarih veya şube değişince aracı ve müsait araçları sıfırlar. */
  onDatesOrBranchChanged(): void {
    this.selectedVehicle.set(null);
    this.availableVehicles.set([]);
  }

  // ==================== STEP 3: MÜSAİT ARAÇLAR ====================
  /** Seçilen tarih aralığında müsait araçları getirir. */
  loadAvailableVehicles(): void {
    if (!this.isStep2Valid()) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Uyarı',
        detail: 'Önce tarih ve şube seçin.',
      });
      return;
    }

    this.isLoadingVehicles.set(true);

    const start = this.startDate()!;
    const end = this.endDate()!;

    this.vehicleService
      .getAvailable({
        pageNumber: 1,
        pageSize: 100,
        startDate: start.toISOString(),
        endDate: end.toISOString(),
        isAvailable: true,
      })
      .subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.availableVehicles.set(res.data.items);
          }
        },
        complete: () => this.isLoadingVehicles.set(false),
        error: () => {
          this.isLoadingVehicles.set(false);
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: 'Araçlar yüklenemedi.',
          });
        },
      });
  }

  /** Araç seçildiğinde state'e yazar ve taslağı kaydeder. */
  onVehicleSelected(v: Vehicle): void {
    this.selectedVehicle.set(v);
    this.saveDraft();
  }

  // ==================== STEP 4: KORUMA PAKETİ ====================
  /** Koruma paketinin aktif fiyatlandırmasını döner (default + currently valid). */
  getActivePricing(pkg: ProtectionPackage) {
    return pkg.pricing?.find(p => p.isDefault && p.isCurrentlyValid) ?? null;
  }

  /** Koruma paketi seçili mi? */
  isProtectionSelected(pkgId: string): boolean {
    return this.selectedProtectionPackage()?.id === pkgId;
  }

  /** Koruma paketi seçer / temizler ve taslağı kaydeder. */
  selectProtectionPackage(pkg: ProtectionPackage | null): void {
    this.selectedProtectionPackage.set(pkg);
    this.saveDraft();
  }

  // ==================== STEP 5: EXTRALAR ====================
  /** Aktif ekstraları async yükler. */
  private loadExtrasAsync(): Promise<void> {
    return new Promise((resolve) => {
      this.extraService.getAll().subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            const active = res.data
              .filter((e) => e.isActive)
              .sort((a, b) => a.displayOrder - b.displayOrder);
            this.allExtras.set(active);
          }
        },
        complete: () => resolve(),
      });
    });
  }

  /** Extra seçili mi? */
  isExtraSelected(extraId: string): boolean {
    return this.selectedExtras().some((se) => se.extra.id === extraId);
  }

  /** Extra seç / seçimi kaldır. Seçildiğinde quantity=1 ile ekler. */
  toggleExtra(extra: ExtraSummaryModel): void {
    const current = this.selectedExtras();
    const exists = current.some((se) => se.extra.id === extra.id);

    if (exists) {
      this.selectedExtras.set(current.filter((se) => se.extra.id !== extra.id));
    } else {
      this.selectedExtras.set([
        ...current,
        {
          extra,
          quantity: 1,
          totalPrice: this.calculateExtraTotal(extra, 1),
        },
      ]);
    }
    this.saveDraft();
  }

  /** Bir extranın toplam bedelini hesaplar (günlükse gün × fiyat × adet). */
  private calculateExtraTotal(extra: ExtraSummaryModel, quantity: number): number {
    const days = this.plannedDays();
    const unitPrice = extra.priceType === 'Daily' ? extra.price * Math.max(days, 1) : extra.price;
    return Math.round(unitPrice * quantity * 100) / 100;
  }

  /** Seçili extranın adedini günceller (totalPrice'ı da yeniden hesaplar). */
  updateExtraQuantity(extraId: string, quantity: number): void {
    const q = quantity && quantity >= 1 ? quantity : 1;
    this.selectedExtras.set(
      this.selectedExtras().map((se) =>
        se.extra.id === extraId
          ? { ...se, quantity: q, totalPrice: this.calculateExtraTotal(se.extra, q) }
          : se
      )
    );
    this.saveDraft();
  }

  /** Seçili extranın adedini döner (varsayılan 1). */
  getExtraQuantity(extraId: string): number {
    return this.selectedExtras().find((se) => se.extra.id === extraId)?.quantity ?? 1;
  }

  /** Bir extra + adet için toplam bedeli hesaplar (template'te kullanılır). */
  calculateExtraPrice(item: Pick<SelectedExtra, 'extra' | 'quantity'>): number {
    const d = this.plannedDays();
    const unit = item.extra.priceType === 'Daily' ? item.extra.price * d : item.extra.price;
    return Math.round(unit * item.quantity * 100) / 100;
  }

  // ==================== STEP 6: SUBMIT ====================
  /** Tüm adımlar geçerliyse kiralama oluşturur, başarıda teslimat sayfasına yönlendirir. */
  submit(): void {
    if (!this.isAllValid()) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Uyarı',
        detail: 'Lütfen tüm adımları tamamlayın.',
      });
      return;
    }

    const request = {
      customerId: this.selectedCustomer()!.id,
      vehicleId: this.selectedVehicle()!.id,
      pickupBranchId: this.selectedPickupBranch()!.id!,
      returnBranchId: this.selectedReturnBranch()?.id ?? null,
      startDate: this.startDate()?.toISOString() ?? new Date().toISOString(),
      endDate: this.endDate()!.toISOString(),
      notes: this.notes().trim() || null,
      protectionPackageId: this.selectedProtectionPackage()?.id ?? null,
      extras: this.selectedExtras().map((se) => ({
        extraProductId: se.extra.id,
        quantity: se.quantity,
      })),
      paymentId: this.paymentIdInput(),
    };

    this.isSubmitting.set(true);
    this.rentalService.create(request).subscribe({
      next: (res) => {
        if (res.isSuccessful) {
          this.messageService.add({
            severity: 'success',
            summary: 'Başarılı',
            detail: 'Kiralama oluşturuldu.',
          });
          localStorage.removeItem('rental_current_step');
          localStorage.removeItem('rental_draft');

          // Kiralama oluşturuldu → teslimat (pickup inspection) sayfasına yönlendir
          this.router.navigate(['/admin/inspections', res.data, 'pickup'], {
            queryParams: { type: 'rental' }
          });
        }
      },
      error: (err) => {
        this.isSubmitting.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: err?.error?.errorMessages?.[0] || 'Kiralama oluşturulamadı.',
        });
      },
      complete: () => this.isSubmitting.set(false),
    });
  }

  // ==================== YARDIMCI METOTLAR ====================
  /** Araç görsel URL'ini tam adrese çevirir. */
  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl) return 'assets/no-image.png';
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) return imageUrl;
    const baseUrl = environment.apiUrl.replace(/\/api\/?$/, '');
    const path = imageUrl.startsWith('/') ? imageUrl : `/${imageUrl}`;
    return `${baseUrl}${path}`;
  }

  /** Sihirbazı iptal eder, taslağı temizler, listeye döner. */
  cancel(): void {
    localStorage.removeItem('rental_current_step');
    localStorage.removeItem('rental_draft');
    this.router.navigate(['/admin/rentals']);
  }

  /** ProtectionLevel enum'unu Türkçe etikete çevirir. */
  getProtectionLevelLabel(level: ProtectionLevel): string {
    const labels: Record<ProtectionLevel, string> = {
      [ProtectionLevel.Basic]: 'Temel',
      [ProtectionLevel.Standard]: 'Standart',
      [ProtectionLevel.Plus]: 'Artı',
      [ProtectionLevel.Premium]: 'Premium',
      [ProtectionLevel.Platinum]: 'Platin'
    };
    return labels[level] ?? 'Bilinmiyor';
  }

  /** DeductibleType enum'unu Türkçe etikete çevirir. */
  getDeductibleLabel(type: DeductibleType): string {
    const labels: Record<DeductibleType, string> = {
      [DeductibleType.WithDeductible]: 'Muafiyetli',
      [DeductibleType.ZeroDeductible]: 'Muafiyetsiz',
      [DeductibleType.ReducedDeductible]: 'Düşük Muafiyetli'
    };
    return labels[type] ?? 'Bilinmiyor';
  }

  /** DeductibleType için PrimeNG tag severity döner. */
  getDeductibleSeverity(type: DeductibleType): 'success' | 'warn' | 'info' {
    switch (type) {
      case DeductibleType.ZeroDeductible: return 'success';
      case DeductibleType.ReducedDeductible: return 'info';
      default: return 'warn';
    }
  }
}